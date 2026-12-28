using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Sehatak.Core.Common;
using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The official WhatsApp Cloud API of Meta.</summary>
public class MetaWhatsAppSender(HttpClient http, WhatsAppOptions options) : IWhatsAppSender
{
    private const string Language = "ar";

    // Problems of the account, the number or the payment, not of this patient's message:
    // it goes out once they are solved. The list is in Meta's page of Cloud API error codes.
    private static readonly HashSet<string> SetupErrors =
        ["4", "10", "190", "200", "368", "80007", "130429", "131000", "131005", "131016", "131031", "131042", "131048", "133010"];

    // The template doesn't exist, isn't approved, is paused or is disabled
    private static readonly HashSet<string> TemplateErrors = ["132001", "132015", "132016"];

    public bool IsConnected => true;

    public async Task<WhatsAppSendResult> SendTemplateAsync(
        string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default)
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
            var reply = await CallAsync(HttpMethod.Post, $"{options.PhoneNumberId}/messages", content, cancellationToken);
            if (reply.IsSuccess)
                return new WhatsAppSendResult(
                    WhatsAppSendOutcome.Accepted, Read(reply.Body, json => json.GetProperty("messages")[0].GetProperty("id").GetString()));

            var outcome = reply.Code != null && TemplateErrors.Contains(reply.Code) ? WhatsAppSendOutcome.TemplateUnavailable
                : reply.IsTemporary ? WhatsAppSendOutcome.TryLater
                : WhatsAppSendOutcome.Refused;
            return new WhatsAppSendResult(outcome, Error: reply.Error);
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
        string template, string body, IReadOnlyList<string> examples, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = $"{options.BusinessAccountId}/message_templates";
            var found = await CallAsync(HttpMethod.Get, $"{path}?name={template}&fields=name,language,status,rejected_reason", null, cancellationToken);
            if (!found.IsSuccess) return new WhatsAppTemplateResult(null, found.Error);

            // The name filter also finds longer names
            var current = Read<JsonElement?>(found.Body, json => json.GetProperty("data").EnumerateArray()
                .Where(t => t.GetProperty("name").GetString() == template && t.GetProperty("language").GetString() == Language)
                .Select(t => (JsonElement?)t.Clone()).FirstOrDefault());
            if (current is { } existing) return ToResult(existing);

            var created = await CallAsync(HttpMethod.Post, path, new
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
            if (created.IsSuccess) return Read<WhatsAppTemplateResult>(created.Body, ToResult) ?? new WhatsAppTemplateResult(WhatsAppTemplateStatus.Pending);
            return created.IsTemporary
                ? new WhatsAppTemplateResult(null, created.Error)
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

    private record Reply(bool IsSuccess, string Body, bool IsTemporary, string? Code, string Error);

    private async Task<Reply> CallAsync(HttpMethod method, string path, object? content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, $"{options.BaseUrl.TrimEnd('/')}/{path}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.AccessToken);
        if (content != null) request.Content = JsonContent.Create(content);

        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var code = response.IsSuccessStatusCode ? null : Read(body, json => json.GetProperty("error").GetProperty("code").ToString());
        var isTemporary = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.TooManyRequests
            || (int)response.StatusCode >= 500 || (code != null && SetupErrors.Contains(code));
        return new Reply(response.IsSuccessStatusCode, body, isTemporary, code, $"HTTP {(int)response.StatusCode}, code {code}");
    }

    private static T? Read<T>(string body, Func<JsonElement, T?> read)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            return read(json.RootElement);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            return default;
        }
    }
}
