using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.WhatsApp;

/// <param name="IsTemporary">The same request may work later.</param>
/// <param name="Error">What Meta said, without the patient's details.</param>
public record MetaReply(bool IsSuccess, string Body, bool IsTemporary, string? Code, string Error)
{
    /// <summary>What the clinic has to solve at Meta before anything is sent again.</summary>
    public WhatsAppAccountProblem? Problem => MetaApi.ProblemOf(Code);

    public T? Read<T>(Func<JsonElement, T?> read)
    {
        try
        {
            using var json = JsonDocument.Parse(Body);
            return read(json.RootElement);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            return default;
        }
    }
}

/// <summary>The calls to Meta's Graph API.</summary>
public class MetaApi(HttpClient http, WhatsAppOptions options)
{
    // The list is in Meta's page of Cloud API error codes
    private static readonly HashSet<string> LinkErrors = ["10", "190", "200", "131005"];
    private static readonly HashSet<string> RestrictedErrors = ["368", "131031", "133010"];
    private const string PaymentError = "131042";

    // Too many calls, or Meta itself is down
    private static readonly HashSet<string> TemporaryErrors = ["4", "80007", "130429", "131000", "131016", "131048"];

    public static WhatsAppAccountProblem? ProblemOf(string? code) =>
        code == null ? null
        : LinkErrors.Contains(code) ? WhatsAppAccountProblem.Link
        : RestrictedErrors.Contains(code) ? WhatsAppAccountProblem.Restricted
        : code == PaymentError ? WhatsAppAccountProblem.Payment
        : null;

    public async Task<MetaReply> CallAsync(
        HttpMethod method, string path, string? accessToken, object? content = null, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(method, $"{options.BaseUrl.TrimEnd('/')}/{path}");
        if (accessToken != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (content != null) request.Content = JsonContent.Create(content);

        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var reply = new MetaReply(response.IsSuccessStatusCode, body, false, null, string.Empty);
        if (reply.IsSuccess) return reply;

        var code = reply.Read(json => json.GetProperty("error").GetProperty("code").ToString());
        // A problem of the account, not of this patient's message: it goes out once the clinic solves it
        var isTemporary = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.TooManyRequests
            || (int)response.StatusCode >= 500 || (code != null && TemporaryErrors.Contains(code)) || ProblemOf(code) != null;
        return reply with { IsTemporary = isTemporary, Code = code, Error = $"HTTP {(int)response.StatusCode}, code {code}" };
    }
}
