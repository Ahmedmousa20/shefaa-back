using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;

namespace Sehatak.Infrastructure.Repository;

public interface IWhatsAppMessageRepository : IGenericRepository<WhatsAppMessage>
{
    /// <summary>Bookings that may need a message now, of patients who agreed to receive them.</summary>
    Task<List<Appointment>> GetCandidatesAsync(DateOnly today, DateOnly lastDay, DateTime changedSince, List<int> doctorIds);
    Task<List<WhatsAppMessage>> GetByAppointmentsAsync(List<int> appointmentIds);
    /// <summary>A page of the log, the newest first. Cleared rows aren't in it.</summary>
    Task<(List<WhatsAppMessage> Items, int Total)> SearchAsync(int doctorId, WhatsAppMessageFilterParams filter, int pageNumber, int pageSize);
    /// <summary>How many messages of each type the log has.</summary>
    Task<Dictionary<int, int>> GetCountsAsync(int doctorId);
    Task ClearAsync(int doctorId);
    /// <summary>Moves a message to a new status when it is in one of the earlier ones. Returns its clinic, or null.</summary>
    Task<int?> UpdateStatusAsync(string providerMessageId, string status, string[] earlier, string? error);
    /// <summary>Adds the row, or returns false when this message already has one.</summary>
    Task<bool> TryClaimAsync(WhatsAppMessage message);
    Task ReleaseAsync(WhatsAppMessage message);
}
