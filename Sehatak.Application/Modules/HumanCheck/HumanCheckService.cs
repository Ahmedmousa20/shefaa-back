using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Sehatak.Application.Modules.HumanCheck;

public class HumanCheckService(HttpClient client, TurnstileOptions options, ILogger<HumanCheckService> logger)
{
    // https://developers.cloudflare.com/turnstile/get-started/server-side-validation/
    private const string VerifyUrl = "https://challenges.cloudflare.com/turnstile/v0/siteverify";
    private const int MaxTokenLength = 2048;

    private record Answer(bool Success);

    public async Task<bool> IsHumanAsync(string? token, CancellationToken cancellationToken)
    {
        if (options.IsEmpty) return true;
        if (string.IsNullOrEmpty(token) || token.Length > MaxTokenLength) return false;

        try
        {
            using var response = await client.PostAsJsonAsync(VerifyUrl, new { secret = options.SecretKey, response = token }, cancellationToken);
            return (await response.Content.ReadFromJsonAsync<Answer>(cancellationToken))?.Success == true;
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Patients can still book while Cloudflare is down. The other limits stay.
            logger.LogWarning(e, "Turnstile didn't answer, so a form went through without its check");
            return true;
        }
    }
}
