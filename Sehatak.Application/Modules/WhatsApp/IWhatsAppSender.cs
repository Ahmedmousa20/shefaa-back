using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The connection to the WhatsApp provider.</summary>
public interface IWhatsAppSender
{
    bool IsConnected { get; }

    /// <summary>Sends one approved template. The values fill its variables in order.</summary>
    Task<WhatsAppSendResult> SendTemplateAsync(
        string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default);

    /// <summary>Asks for the state of a template, and submits it for approval when the provider doesn't have it.</summary>
    Task<WhatsAppTemplateResult> SubmitTemplateAsync(
        string template, string body, IReadOnlyList<string> examples, CancellationToken cancellationToken = default);
}

public enum WhatsAppSendOutcome
{
    /// <summary>The provider accepted the message. It doesn't mean that it reached the phone.</summary>
    Accepted,
    /// <summary>The provider refused this message, so sending it again won't help.</summary>
    Refused,
    /// <summary>Nothing was sent because of a problem on the way, such as the token or the network.</summary>
    TryLater,
    /// <summary>Nothing was sent because the template isn't approved any more.</summary>
    TemplateUnavailable
}

/// <param name="Error">What the provider said, without the patient's details.</param>
public record WhatsAppSendResult(WhatsAppSendOutcome Outcome, string? MessageId = null, string? Error = null);

/// <param name="Status">Null when the provider can't be asked now.</param>
/// <param name="Reason">Why the text was rejected, or why the provider can't be asked.</param>
public record WhatsAppTemplateResult(WhatsAppTemplateStatus? Status, string? Reason = null);
