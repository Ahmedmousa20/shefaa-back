namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>
/// The "WhatsApp" section of the configuration: the platform's own app at Meta, that clinics link their numbers to.
/// docs/WHATSAPP.md says where each value comes from.
/// </summary>
public class WhatsAppOptions
{
    public string? AppId { get; set; }
    public string? AppSecret { get; set; }
    /// <summary>The "Facebook Login for Business" configuration that opens the linking window.</summary>
    public string? ConfigurationId { get; set; }
    /// <summary>Encrypts the clinics' keys in the database. Changing it makes every clinic link its number again.</summary>
    public string? TokenKey { get; set; }
    /// <summary>The word that Meta sends back when it checks our webhook address. Empty until there is a public address.</summary>
    public string? WebhookVerifyToken { get; set; }

    public string BaseUrl { get; set; } = "https://graph.facebook.com/v27.0";

    public string ApiVersion => BaseUrl.TrimEnd('/').Split('/')[^1];

    public bool IsComplete => !string.IsNullOrWhiteSpace(AppId) && !string.IsNullOrWhiteSpace(AppSecret)
        && !string.IsNullOrWhiteSpace(ConfigurationId) && TokenKey?.Length >= 32;

    public bool TracksDelivery => IsComplete && !string.IsNullOrWhiteSpace(WebhookVerifyToken);
}
