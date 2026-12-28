namespace Sehatak.Application.Modules.WhatsApp;

// Used until the WhatsApp section of the configuration is filled in. Nothing is sent and nothing is reported as sent.
public class NotConnectedWhatsAppSender : IWhatsAppSender
{
    public bool IsConnected => false;

    public Task<WhatsAppSendResult> SendTemplateAsync(
        string mobile, string template, IReadOnlyList<string> values, CancellationToken cancellationToken = default) =>
        Task.FromResult(new WhatsAppSendResult(WhatsAppSendOutcome.TryLater, Error: "Not connected"));

    public Task<WhatsAppTemplateResult> SubmitTemplateAsync(
        string template, string body, IReadOnlyList<string> examples, CancellationToken cancellationToken = default) =>
        Task.FromResult(new WhatsAppTemplateResult(null, "Not connected"));
}
