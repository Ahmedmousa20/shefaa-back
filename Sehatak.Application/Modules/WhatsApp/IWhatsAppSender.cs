namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The connection to the WhatsApp provider.</summary>
public interface IWhatsAppSender
{
    bool IsConnected { get; }

    /// <summary>Sends one approved template. The values fill its variables in order.</summary>
    Task<WhatsAppSendResult> SendTemplateAsync(
        string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default);
}

public enum WhatsAppSendOutcome
{
    /// <summary>The provider accepted the message. It doesn't mean that it reached the phone.</summary>
    Accepted,
    /// <summary>The provider refused this message, so sending it again won't help.</summary>
    Refused,
    /// <summary>Nothing was sent because of a problem on the way, such as the token or the network.</summary>
    TryLater
}

/// <param name="Error">What the provider said, without the patient's details.</param>
public record WhatsAppSendResult(WhatsAppSendOutcome Outcome, string? MessageId = null, string? Error = null);
