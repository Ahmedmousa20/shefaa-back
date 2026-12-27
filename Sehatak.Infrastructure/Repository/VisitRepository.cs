using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class VisitRepository(ApplicationDbContext context) : GenericRepository<Visit>(context), IVisitRepository
{
    public Task<List<Visit>> GetByPatientAsync(int patientId) =>
        GetAll().AsNoTracking()
            .Where(v => v.FkPatientId == patientId)
            .Include(v => v.Prescriptions)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();

    public Task<Visit?> GetDetailsAsync(int id) =>
        GetAll().AsNoTracking()
            .Include(v => v.Prescriptions)
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
            .Include(v => v.Appointment).ThenInclude(a => a!.Branch)
            .FirstOrDefaultAsync(v => v.Id == id);

    public Task<Visit?> GetByAppointmentAsync(int appointmentId) =>
        GetAll().Include(v => v.Prescriptions).FirstOrDefaultAsync(v => v.FkAppointmentId == appointmentId);
}
