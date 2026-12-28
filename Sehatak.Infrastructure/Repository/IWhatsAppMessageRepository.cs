using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IWhatsAppMessageRepository : IGenericRepository<WhatsAppMessage>
{
    /// <summary>Bookings that may need a message now, of patients who agreed to receive them.</summary>
    Task<List<Appointment>> GetCandidatesAsync(DateOnly today, DateOnly lastDay, DateTime changedSince, List<int> doctorIds);
    Task<List<WhatsAppMessage>> GetByAppointmentsAsync(List<int> appointmentIds);
    Task<List<WhatsAppMessage>> GetLatestAsync(int doctorId, int count);
    /// <summary>Adds the row, or returns false when this message already has one.</summary>
    Task<bool> TryClaimAsync(WhatsAppMessage message);
    Task ReleaseAsync(WhatsAppMessage message);
}
