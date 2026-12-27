namespace Sehatak.Application.Modules.WhatsApp;

// The connection to the WhatsApp provider. A real provider replaces NotConnectedWhatsAppSender once one is chosen.
public interface IWhatsAppSender
{
    bool IsConnected { get; }

    // True only when the provider accepted the message
    Task<bool> SendAsync(string mobile, string text);
}
