namespace Sehatak.Application.Modules.WhatsApp;

// No provider is connected, so nothing is sent and nothing is reported as sent
public class NotConnectedWhatsAppSender : IWhatsAppSender
{
    public bool IsConnected => false;

    public Task<bool> SendAsync(string mobile, string text) => Task.FromResult(false);
}
