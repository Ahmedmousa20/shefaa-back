using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class WhatsAppMessageRepository(ApplicationDbContext context)
    : GenericRepository<WhatsAppMessage>(context), IWhatsAppMessageRepository
{
    private readonly ApplicationDbContext _context = context;

    public Task<List<Appointment>> GetCandidatesAsync(DateOnly today, DateOnly lastDay, DateTime changedSince, List<int> doctorIds)
    {
        return _context.Appointments.AsNoTracking()
            .Where(a => doctorIds.Contains(a.FkDoctorId) && a.Patient!.WhatsappOptIn && a.Doctor!.IsActive)
            .Where(a => a.Status == (int)AppointmentStatus.Completed
                ? a.LastUpdateDate >= changedSince
                : (a.Status == (int)AppointmentStatus.Pending || a.Status == (int)AppointmentStatus.Confirmed)
                    && a.ReservesSlot && a.AppointmentDate >= today
                    && (a.AppointmentDate <= lastDay || (a.LastUpdateDate ?? a.CreationDate) >= changedSince))
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Include(a => a.Branch)
            .OrderBy(a => a.AppointmentDate).ThenBy(a => a.TimeSlot)
            .ToListAsync();
    }

    public Task<List<WhatsAppMessage>> GetByAppointmentsAsync(List<int> appointmentIds) =>
        FindByCondition(m => m.FkAppointmentId != null && appointmentIds.Contains(m.FkAppointmentId.Value)).ToListAsync();

    public Task<List<WhatsAppMessage>> GetLatestAsync(int doctorId, int count) =>
        FindByCondition(m => m.FkDoctorId == doctorId)
            .Include(m => m.Patient)
            .Include(m => m.AutomationRule)
            .OrderByDescending(m => m.Id)
            .Take(count)
            .ToListAsync();

    public async Task<bool> TryClaimAsync(WhatsAppMessage message)
    {
        _context.Add(message);
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            _context.Entry(message).State = EntityState.Detached;
            return false;
        }
    }

    public Task ReleaseAsync(WhatsAppMessage message)
    {
        _context.Remove(message);
        return _context.SaveChangesAsync();
    }
}
