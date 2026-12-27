namespace Sehatak.Application.Modules.WhatsApp;

public interface IWhatsAppNotifier
{
    /// <summary>Sends every confirmation, reminder and follow-up that is due now, each one once.</summary>
    Task SendDueAsync(CancellationToken cancellationToken);
}
