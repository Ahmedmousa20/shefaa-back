using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Sehatak.Core.Common;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The official WhatsApp Cloud API of Meta.</summary>
public class MetaWhatsAppSender(HttpClient http, WhatsAppOptions options) : IWhatsAppSender
{
    // Problems of the account, the number, the payment or the template, not of this patient's message:
    // it goes out once they are solved. The list is in Meta's page of Cloud API error codes.
    private static readonly HashSet<string> SetupErrors =
        ["4", "10", "190", "200", "368", "80007", "130429", "131000", "131005", "131016", "131031", "131042", "131048", "132001", "132015", "132016", "133010"];

    public bool IsConnected => true;

    public async Task<WhatsAppSendResult> SendTemplateAsync(
        string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{options.BaseUrl.TrimEnd('/')}/{options.PhoneNumberId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.AccessToken);
        request.Content = JsonContent.Create(new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = MobileNumber.ToInternational(mobile),
            type = "template",
            template = new
            {
                name = template,
                language = new { code = WhatsAppTemplates.Language },
                components = new[] { new { type = "body", parameters = values.Select(text => new { type = "text", text }) } }
            }
        });

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (response.IsSuccessStatusCode)
                return new WhatsAppSendResult(WhatsAppSendOutcome.Accepted, ReadMessageId(body));

            var code = ReadErrorCode(body);
            var isTemporary = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.TooManyRequests
                || (int)response.StatusCode >= 500 || (code != null && SetupErrors.Contains(code));
            return new WhatsAppSendResult(
                isTemporary ? WhatsAppSendOutcome.TryLater : WhatsAppSendOutcome.Refused,
                Error: $"HTTP {(int)response.StatusCode}, code {code}");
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

    private static string? ReadMessageId(string body) => Read(body, json => json.GetProperty("messages")[0].GetProperty("id").GetString());

    private static string? ReadErrorCode(string body) => Read(body, json => json.GetProperty("error").GetProperty("code").ToString());

    private static string? Read(string body, Func<JsonElement, string?> read)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            return read(json.RootElement);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            return null;
        }
    }
}
