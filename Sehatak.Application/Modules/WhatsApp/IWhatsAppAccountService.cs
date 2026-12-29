using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>The number that each clinic links, through Meta's own window (Embedded Signup).</summary>
public interface IWhatsAppAccountService
{
    Task<WhatsAppAccountModel> GetAsync(int doctorId);
    /// <summary>Whether messages of this clinic can go out now.</summary>
    Task<bool> IsConnectedAsync(int doctorId);
    /// <summary>Finishes the linking with what Meta's window gave, or replaces the clinic's number.</summary>
    Task<WhatsAppAccountModel> ConnectAsync(int doctorId, ConnectWhatsAppModel model);
    Task DisconnectAsync(int doctorId);
}
