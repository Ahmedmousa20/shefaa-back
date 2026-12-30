using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class VisitRepository(ApplicationDbContext context) : GenericRepository<Visit>(context), IVisitRepository
{
    // A cancelled or missed follow-up makes room for a new one
    private static readonly int[] Closed = [(int)AppointmentStatus.Cancelled, (int)AppointmentStatus.NoShow];

    public Task<List<Visit>> GetByPatientAsync(int patientId) =>
        GetAll().AsNoTracking()
            .Where(v => v.FkPatientId == patientId)
            .Include(v => v.Prescriptions).ThenInclude(p => p.Items).ThenInclude(i => i.Drug)
            .Include(v => v.Prescriptions).ThenInclude(p => p.Changes)
            .Include(v => v.Requests)
            .Include(v => v.Appointment).ThenInclude(a => a!.FollowUps.Where(c => !Closed.Contains(c.Status))).ThenInclude(c => c.Branch)
            .OrderByDescending(v => v.VisitDate)
            .AsSplitQuery()
            .ToListAsync();

    public Task<Visit?> GetDetailsAsync(int id) =>
        GetAll().AsNoTracking()
            .Include(v => v.Prescriptions).ThenInclude(p => p.Items).ThenInclude(i => i.Drug)
            .Include(v => v.Requests)
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
            .Include(v => v.Appointment).ThenInclude(a => a!.Branch)
            .Include(v => v.Appointment).ThenInclude(a => a!.FollowUps.Where(c => !Closed.Contains(c.Status))).ThenInclude(c => c.Branch)
            .FirstOrDefaultAsync(v => v.Id == id);

    public Task<Visit?> GetByAppointmentAsync(int appointmentId) =>
        GetAll()
            .Include(v => v.Prescriptions).ThenInclude(p => p.Items).ThenInclude(i => i.Drug)
            .Include(v => v.Requests)
            .FirstOrDefaultAsync(v => v.FkAppointmentId == appointmentId);
}
