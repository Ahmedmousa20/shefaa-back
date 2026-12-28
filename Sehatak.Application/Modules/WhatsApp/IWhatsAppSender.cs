using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The connection to the WhatsApp provider.</summary>
public interface IWhatsAppSender
{
    /// <summary>False until the platform's app at Meta is set up.</summary>
    bool IsAvailable { get; }

    /// <summary>Sends one approved template from the clinic's number. The values fill its variables in order.</summary>
    Task<WhatsAppSendResult> SendTemplateAsync(
        WhatsAppConnection clinic, string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default);

    /// <summary>Asks for the state of a template, and submits it for approval when the provider doesn't have it.</summary>
    Task<WhatsAppTemplateResult> SubmitTemplateAsync(
        WhatsAppConnection clinic, string template, string body, IReadOnlyList<string> examples, CancellationToken cancellationToken = default);
}

/// <summary>Where one clinic's messages go out from.</summary>
public record WhatsAppConnection(string PhoneNumberId, string BusinessAccountId, string AccessToken);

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
/// <param name="Problem">What the clinic has to solve at Meta, when that is the reason.</param>
public record WhatsAppSendResult(
    WhatsAppSendOutcome Outcome, string? MessageId = null, string? Error = null, WhatsAppAccountProblem? Problem = null);

/// <param name="Status">Null when the provider can't be asked now.</param>
/// <param name="Reason">Why the text was rejected, or why the provider can't be asked.</param>
/// <param name="Problem">What the clinic has to solve at Meta, when that is the reason.</param>
public record WhatsAppTemplateResult(WhatsAppTemplateStatus? Status, string? Reason = null, WhatsAppAccountProblem? Problem = null);
