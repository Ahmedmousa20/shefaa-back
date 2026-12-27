using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class AppointmentRepository(ApplicationDbContext context)
    : GenericRepository<Appointment>(context), IAppointmentRepository
{
    public Task<List<Appointment>> GetReservedAsync(int branchId, DateOnly date, int? exceptId = null) =>
        FindByCondition(a => a.FkBranchId == branchId
                && a.AppointmentDate == date
                && a.ReservesSlot
                && a.Id != exceptId
                && a.Status != (int)AppointmentStatus.Cancelled
                && a.Status != (int)AppointmentStatus.NoShow)
            .ToListAsync();

    public Task<List<Appointment>> GetByDateAsync(int doctorId, DateOnly date) =>
        FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == date)
            .Include(a => a.Patient)
            .Include(a => a.Branch)
            .ToListAsync();

    public async Task<int> GetLastQueueNumberAsync(int doctorId, DateOnly date) =>
        await FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == date)
            .MaxAsync(a => a.QueueNumber) ?? 0;
}
