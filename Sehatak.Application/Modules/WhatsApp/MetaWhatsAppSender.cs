using System.Text.Json;
using Sehatak.Core.Common;
using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The official WhatsApp Cloud API of Meta.</summary>
public class MetaWhatsAppSender(MetaApi meta) : IWhatsAppSender
{
    private const string Language = "ar";

    // The template doesn't exist, isn't approved, is paused or is disabled
    private static readonly HashSet<string> TemplateErrors = ["132001", "132015", "132016"];

    public bool IsAvailable => true;

    public async Task<WhatsAppSendResult> SendTemplateAsync(
        WhatsAppConnection clinic, string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default)
    {
        var content = new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = MobileNumber.ToInternational(mobile),
            type = "template",
            template = new
            {
                name = template,
                language = new { code = Language },
                components = values.Count == 0
                    ? []
                    : new[] { new { type = "body", parameters = values.Select(text => new { type = "text", text }) } }
            }
        };

        try
        {
            var reply = await meta.CallAsync(HttpMethod.Post, $"{clinic.PhoneNumberId}/messages", clinic.AccessToken, content, cancellationToken);
            if (reply.IsSuccess)
                return new WhatsAppSendResult(
                    WhatsAppSendOutcome.Accepted, reply.Read(json => json.GetProperty("messages")[0].GetProperty("id").GetString()));

            var outcome = reply.Code != null && TemplateErrors.Contains(reply.Code) ? WhatsAppSendOutcome.TemplateUnavailable
                : reply.IsTemporary ? WhatsAppSendOutcome.TryLater
                : WhatsAppSendOutcome.Refused;
            return new WhatsAppSendResult(outcome, Error: reply.Error, Problem: reply.Problem);
        }
        catch (HttpRequestException)
        {
            return new WhatsAppSendResult(WhatsAppSendOutcome.TryLater, Error: "No connection");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // It may have been sent before the time ran out, and a second copy is worse than none
            return new WhatsAppSendResult(WhatsAppSendOutcome.Refused, Error: "Timeout");
        }
    }

    public async Task<WhatsAppTemplateResult> SubmitTemplateAsync(
        WhatsAppConnection clinic, string template, string body, IReadOnlyList<string> examples, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = $"{clinic.BusinessAccountId}/message_templates";
            var found = await meta.CallAsync(
                HttpMethod.Get, $"{path}?name={template}&fields=name,language,status,rejected_reason", clinic.AccessToken, null, cancellationToken);
            if (!found.IsSuccess) return new WhatsAppTemplateResult(null, found.Error, found.Problem);

            // The name filter also finds longer names
            var current = found.Read<JsonElement?>(json => json.GetProperty("data").EnumerateArray()
                .Where(t => t.GetProperty("name").GetString() == template && t.GetProperty("language").GetString() == Language)
                .Select(t => (JsonElement?)t.Clone()).FirstOrDefault());
            if (current is { } existing) return ToResult(existing);

            var created = await meta.CallAsync(HttpMethod.Post, path, clinic.AccessToken, new
            {
                name = template,
                category = "UTILITY",
                language = Language,
                components = new[]
                {
                    examples.Count == 0
                        ? (object)new { type = "BODY", text = body }
                        : new { type = "BODY", text = body, example = new { body_text = new[] { examples } } }
                }
            }, cancellationToken);
            if (created.IsSuccess) return created.Read<WhatsAppTemplateResult>(ToResult) ?? new WhatsAppTemplateResult(WhatsAppTemplateStatus.Pending);
            return created.IsTemporary
                ? new WhatsAppTemplateResult(null, created.Error, created.Problem)
                : new WhatsAppTemplateResult(WhatsAppTemplateStatus.Rejected, created.Error);
        }
        catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // The next check finds the template if it was created
            return new WhatsAppTemplateResult(null, "No connection");
        }
    }

    private static WhatsAppTemplateResult ToResult(JsonElement template)
    {
        var reason = template.TryGetProperty("rejected_reason", out var value) ? value.GetString() : null;
        return template.GetProperty("status").GetString() switch
        {
            "APPROVED" => new WhatsAppTemplateResult(WhatsAppTemplateStatus.Approved),
            "REJECTED" or "DISABLED" => new WhatsAppTemplateResult(WhatsAppTemplateStatus.Rejected, reason == "NONE" ? null : reason),
            // In review, or paused for a while
            _ => new WhatsAppTemplateResult(WhatsAppTemplateStatus.Pending)
        };
    }
}
