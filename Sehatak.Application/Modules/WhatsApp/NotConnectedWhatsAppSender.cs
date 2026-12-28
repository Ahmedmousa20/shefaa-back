namespace Sehatak.Application.Modules.WhatsApp;

// Used until the platform's app at Meta is in the WhatsApp section of the configuration. Nothing is sent and nothing is reported as sent.
public class NotConnectedWhatsAppSender : IWhatsAppSender
{
    public bool IsAvailable => false;

    public Task<WhatsAppSendResult> SendTemplateAsync(
        WhatsAppConnection clinic, string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default) =>
        Task.FromResult(new WhatsAppSendResult(WhatsAppSendOutcome.TryLater, Error: "Not connected"));

    public Task<WhatsAppTemplateResult> SubmitTemplateAsync(
        WhatsAppConnection clinic, string template, string body, IReadOnlyList<string> examples, CancellationToken cancellationToken = default) =>
        Task.FromResult(new WhatsAppTemplateResult(null, "Not connected"));
}
