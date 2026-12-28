using System.Text.Json;
using AutoMapper;
using Microsoft.Extensions.Logging;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.WhatsApp;

/// <remarks>The steps are Meta's own, from its page "Onboarding business customers as a Tech Provider".</remarks>
public class WhatsAppAccountService(
    IWhatsAppAccountRepository repository,
    IAutomationRuleRepository ruleRepository,
    IUnitOfWork unitOfWork,
    MetaApi meta,
    WhatsAppSecrets secrets,
    WhatsAppOptions options,
    IMapper mapper,
    ILogger<WhatsAppAccountService> logger) : IWhatsAppAccountService
{
    // The number has a two-step PIN that another provider set
    private static readonly HashSet<string> PinErrors = ["133005", "133008", "133009"];

    private record Number(string Id, string DisplayNumber, string? VerifiedName, bool IsRegistered, bool IsOnBusinessApp);

    public async Task<WhatsAppAccountModel> GetAsync(int doctorId)
    {
        var account = await repository.GetByDoctorAsync(doctorId);
        var model = account == null ? new WhatsAppAccountModel() : mapper.Map<WhatsAppAccountModel>(account);
        if (account != null) model.Problem = ProblemOf(account);
        model.IsAvailable = options.IsComplete;
        model.TracksDelivery = options.TracksDelivery;
        if (options.IsComplete)
            (model.AppId, model.ConfigurationId, model.ApiVersion) = (options.AppId, options.ConfigurationId, options.ApiVersion);
        return model;
    }

    public async Task<bool> IsConnectedAsync(int doctorId) =>
        options.IsComplete && await repository.GetByDoctorAsync(doctorId) is { } account && ProblemOf(account) == null;

    public async Task<WhatsAppAccountModel> ConnectAsync(int doctorId, ConnectWhatsAppModel model)
    {
        if (!options.IsComplete)
            throw new BusinessValidationException("Linking a number isn't available yet.", "WHATSAPP.NOT_AVAILABLE");

        var (token, expiresAt) = await GetTokenAsync(model.Code);
        var number = await GetNumberAsync(model, token);
        if (await repository.IsNumberTakenAsync(number.Id, doctorId)) throw NumberTaken();

        // Without this, Meta doesn't report what happened to the clinic's messages
        Require(
            await CallAsync(HttpMethod.Post, $"{model.BusinessAccountId}/subscribed_apps", token), "WHATSAPP.LINK_FAILED");
        if (!number.IsRegistered && !number.IsOnBusinessApp)
        {
            var registered = await CallAsync(HttpMethod.Post, $"{number.Id}/register", token,
                new { messaging_product = "whatsapp", pin = secrets.PinOf(number.Id) });
            Require(registered, registered.Code != null && PinErrors.Contains(registered.Code) ? "WHATSAPP.HAS_PIN" : "WHATSAPP.LINK_FAILED");
        }

        // The lock is one for all clinics, because two of them could bring the same number at once
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await repository.IsNumberTakenAsync(number.Id, doctorId)) throw NumberTaken();

            var account = await repository.GetByDoctorAsync(doctorId);
            if (account?.BusinessAccountId != model.BusinessAccountId) await ruleRepository.ResetTemplatesAsync(doctorId);
            if (account == null)
            {
                account = new WhatsAppAccount { FkDoctorId = doctorId };
                await repository.AddAsync(account);
            }

            account.BusinessAccountId = model.BusinessAccountId;
            account.PhoneNumberId = number.Id;
            account.DisplayNumber = number.DisplayNumber;
            account.VerifiedName = number.VerifiedName;
            account.AccessToken = secrets.Encrypt(token, number.Id);
            account.TokenExpiresAt = expiresAt;
            account.Problem = null;
            account.ConnectedAt = DateTime.UtcNow;
            return await repository.SaveChangesAsync();
        }, "whatsapp-accounts");
        return await GetAsync(doctorId);
    }

    public async Task DisconnectAsync(int doctorId)
    {
        var account = await repository.GetByDoctorAsync(doctorId)
            ?? throw new NotFoundException(nameof(WhatsAppAccount), doctorId);

        // Our side stops first. If Meta can't be reached, only its reports about old messages go on.
        repository.Remove(account);
        await repository.SaveChangesAsync();

        if (!options.IsComplete || secrets.Decrypt(account.AccessToken, account.PhoneNumberId) is not { } token
            || await repository.IsBusinessAccountSharedAsync(account.BusinessAccountId, doctorId)) return;
        try
        {
            var reply = await meta.CallAsync(HttpMethod.Delete, $"{account.BusinessAccountId}/subscribed_apps", token);
            if (!reply.IsSuccess) logger.LogWarning("Meta kept the link of clinic {DoctorId}: {Error}", doctorId, reply.Error);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning("Meta wasn't told that clinic {DoctorId} removed its number", doctorId);
        }
    }

    private WhatsAppAccountProblem? ProblemOf(WhatsAppAccount account) =>
        account.TokenExpiresAt <= DateTime.UtcNow ? WhatsAppAccountProblem.Link : (WhatsAppAccountProblem?)account.Problem;

    private async Task<(string Token, DateTime? ExpiresAt)> GetTokenAsync(string code)
    {
        var reply = await CallAsync(HttpMethod.Get, "oauth/access_token"
            + $"?client_id={Uri.EscapeDataString(options.AppId!)}&client_secret={Uri.EscapeDataString(options.AppSecret!)}&code={Uri.EscapeDataString(code)}");
        // The code lives for five minutes and works once
        Require(reply, "WHATSAPP.CODE_EXPIRED");
        var token = reply.Read(json => json.GetProperty("access_token").GetString())
            ?? throw new BusinessValidationException("Meta didn't give a key.", "WHATSAPP.LINK_FAILED");
        var seconds = reply.Read(json => json.TryGetProperty("expires_in", out var value) ? value.GetInt64() : 0);
        return (token, seconds > 0 ? DateTime.UtcNow.AddSeconds(seconds) : null);
    }

    /// <summary>Asks Meta with the clinic's own key, so nobody can link a number by sending its id.</summary>
    private async Task<Number> GetNumberAsync(ConnectWhatsAppModel model, string token)
    {
        var reply = await CallAsync(HttpMethod.Get,
            $"{model.BusinessAccountId}/phone_numbers?fields=id,display_phone_number,verified_name,platform_type,is_on_biz_app&limit=100", token);
        Require(reply, "WHATSAPP.LINK_FAILED");
        var numbers = reply.Read(json => json.GetProperty("data").EnumerateArray().Select(ToNumber).ToList()) ?? [];

        // Meta's window doesn't name the number when it stays on the WhatsApp Business app
        var candidates = model.PhoneNumberId != null ? numbers.Where(n => n.Id == model.PhoneNumberId).ToList()
            : numbers.Count == 1 ? numbers
            : numbers.Where(n => n.IsOnBusinessApp).ToList();
        return candidates.Count == 1
            ? candidates[0]
            : throw new BusinessValidationException("The number isn't in the account.", "WHATSAPP.NUMBER_NOT_FOUND");
    }

    private static Number ToNumber(JsonElement json)
    {
        string? Text(string name) => json.TryGetProperty(name, out var value) ? value.GetString() : null;
        return new Number(
            json.GetProperty("id").GetString()!, Text("display_phone_number") ?? string.Empty, Text("verified_name"),
            Text("platform_type") == "CLOUD_API",
            json.TryGetProperty("is_on_biz_app", out var isOnApp) && isOnApp.ValueKind == JsonValueKind.True);
    }

    private async Task<MetaReply> CallAsync(HttpMethod method, string path, string? token = null, object? content = null)
    {
        try
        {
            return await meta.CallAsync(method, path, token, content);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            throw Unreachable();
        }
    }

    private void Require(MetaReply reply, string messageKey)
    {
        if (reply.IsSuccess) return;
        logger.LogWarning("Linking a WhatsApp number stopped ({Key}): {Error}", messageKey, reply.Error);
        throw reply.IsTemporary && reply.Problem == null ? Unreachable() : new BusinessValidationException("Meta refused the linking.", messageKey);
    }

    private static BusinessValidationException Unreachable() => new("Meta can't be reached now.", "WHATSAPP.META_UNREACHABLE");

    private static ConflictException NumberTaken() => new("Another clinic linked this number.", "WHATSAPP.NUMBER_TAKEN");
}
