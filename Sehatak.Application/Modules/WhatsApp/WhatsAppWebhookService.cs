using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppWebhookService(
    IWhatsAppMessageRepository repository,
    IWhatsAppAccountRepository accountRepository,
    WhatsAppOptions options,
    ILogger<WhatsAppWebhookService> logger) : IWhatsAppWebhookService
{
    // Reports can arrive in any order, so a message only moves forward. "Read" may come without "delivered".
    private static readonly Dictionary<string, string[]> Earlier = new()
    {
        [WhatsAppMessageStatus.Delivered] = [WhatsAppMessageStatus.Sent],
        [WhatsAppMessageStatus.Read] = [WhatsAppMessageStatus.Sent, WhatsAppMessageStatus.Delivered],
        [WhatsAppMessageStatus.Failed] = [WhatsAppMessageStatus.Sent]
    };

    private record Report(string MessageId, string Status, string? ErrorCode);

    public bool IsVerification(string? mode, string? verifyToken) =>
        options.TracksDelivery && mode == "subscribe" && AreEqual(verifyToken, options.WebhookVerifyToken!);

    public bool IsSigned(byte[] body, string? signature) =>
        options.IsComplete && AreEqual(
            signature, "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.AppSecret!), body)));

    public async Task ReceiveAsync(byte[] body)
    {
        foreach (var report in Read(body))
        {
            if (!Earlier.TryGetValue(report.Status, out var earlier)) continue;

            var error = report.ErrorCode == null ? null : $"code {report.ErrorCode}";
            var doctorId = await repository.UpdateStatusAsync(report.MessageId, report.Status, earlier, error);
            if (doctorId is { } clinic && MetaApi.ProblemOf(report.ErrorCode) is { } problem)
                await accountRepository.SetProblemAsync(clinic, problem);
        }
    }

    private List<Report> Read(byte[] body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            return Items(json.RootElement, "entry").SelectMany(entry => Items(entry, "changes"))
                .Where(change => change.TryGetProperty("value", out _))
                .SelectMany(change => Items(change.GetProperty("value"), "statuses"))
                .Select(status => new Report(
                    status.GetProperty("id").GetString()!, status.GetProperty("status").GetString()!,
                    Items(status, "errors").Select(e => e.GetProperty("code").ToString()).FirstOrDefault()))
                .ToList();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Meta would send it again for a week, and it would fail each time
            logger.LogWarning("A report from Meta has an unknown shape");
            return [];
        }
    }

    private static IEnumerable<JsonElement> Items(JsonElement json, string name) =>
        json.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : [];

    // The time it takes tells nothing about where the two differ
    private static bool AreEqual(string? given, string expected) =>
        given != null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected));
}
