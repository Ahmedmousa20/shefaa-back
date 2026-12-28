namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>What Meta reports about the messages that were sent.</summary>
public interface IWhatsAppWebhookService
{
    /// <summary>Whether the check of our address comes from the app that has our word.</summary>
    bool IsVerification(string? mode, string? verifyToken);
    /// <summary>Whether Meta signed exactly these bytes.</summary>
    bool IsSigned(byte[] body, string? signature);
    /// <summary>Updates the messages that the report names. The same report twice changes nothing.</summary>
    Task ReceiveAsync(byte[] body);
}
