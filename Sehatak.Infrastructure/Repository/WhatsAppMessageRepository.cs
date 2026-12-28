using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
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
            .Include(a => a.SourceAppointment)
            .OrderBy(a => a.AppointmentDate).ThenBy(a => a.TimeSlot)
            .ToListAsync();
    }

    public Task<List<WhatsAppMessage>> GetByAppointmentsAsync(List<int> appointmentIds) =>
        FindByCondition(m => m.FkAppointmentId != null && appointmentIds.Contains(m.FkAppointmentId.Value)).ToListAsync();

    private IQueryable<WhatsAppMessage> Log(int doctorId) =>
        _context.WhatsAppMessages.AsNoTracking().Where(m => m.FkDoctorId == doctorId && m.ClearedAt == null);

    public async Task<(List<WhatsAppMessage> Items, int Total)> SearchAsync(
        int doctorId, WhatsAppMessageFilterParams filter, int pageNumber, int pageSize)
    {
        var query = Log(doctorId);
        if (filter.MessageType is { } type) query = query.Where(m => m.MessageType == (int)type);
        if (!string.IsNullOrEmpty(filter.Status)) query = query.Where(m => m.Status == filter.Status);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(m => m.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(m => m.Patient)
            .Include(m => m.AutomationRule)
            .ToListAsync();
        return (items, total);
    }

    public Task<Dictionary<int, int>> GetCountsAsync(int doctorId) =>
        Log(doctorId).GroupBy(m => m.MessageType).ToDictionaryAsync(g => g.Key, g => g.Count());

    public Task ClearAsync(int doctorId) =>
        _context.WhatsAppMessages
            .Where(m => m.FkDoctorId == doctorId && m.ClearedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.ClearedAt, DateTime.UtcNow).SetProperty(m => m.Content, (string?)null));

    public async Task<int?> UpdateStatusAsync(string providerMessageId, string status, string[] earlier, string? error)
    {
        var message = _context.WhatsAppMessages.Where(m => m.ProviderMessageId == providerMessageId);
        // The condition is in the update itself, so two reports at the same time can't move it back
        var updated = await message.Where(m => earlier.Contains(m.Status))
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, status).SetProperty(m => m.Error, m => error ?? m.Error));
        return updated == 0 ? null : await message.Select(m => (int?)m.FkDoctorId).FirstOrDefaultAsync();
    }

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
