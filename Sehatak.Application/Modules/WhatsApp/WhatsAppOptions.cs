namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The "WhatsApp" section of the configuration. docs/WHATSAPP.md says where each value comes from.</summary>
public class WhatsAppOptions
{
    public string? AccessToken { get; set; }
    public string? PhoneNumberId { get; set; }
    /// <summary>The account that owns the templates.</summary>
    public string? BusinessAccountId { get; set; }
    public string BaseUrl { get; set; } = "https://graph.facebook.com/v23.0";

    public bool IsComplete => !string.IsNullOrWhiteSpace(AccessToken) && !string.IsNullOrWhiteSpace(PhoneNumberId)
        && !string.IsNullOrWhiteSpace(BusinessAccountId);
}
