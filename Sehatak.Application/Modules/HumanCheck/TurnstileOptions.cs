namespace Sehatak.Application.Modules.HumanCheck;

/// <summary>
/// The Turnstile section of appsettings: Cloudflare's free check that a visitor is a person. Both keys come from the
/// Turnstile page of the Cloudflare dashboard. While both are empty the public forms have no check.
/// </summary>
public class TurnstileOptions
{
    public string SiteKey { get; set; } = "";
    public string SecretKey { get; set; } = "";

    public bool IsEmpty => string.IsNullOrWhiteSpace(SiteKey) && string.IsNullOrWhiteSpace(SecretKey);
    public bool IsComplete => !string.IsNullOrWhiteSpace(SiteKey) && !string.IsNullOrWhiteSpace(SecretKey);
}
