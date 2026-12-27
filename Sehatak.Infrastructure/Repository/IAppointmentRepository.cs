using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IAppointmentRepository : IGenericRepository<Appointment>
{
    /// <summary>Appointments that hold a time in the branch on that day (cancelled and no-show ones don't).</summary>
    Task<List<Appointment>> GetReservedAsync(int branchId, DateOnly date, int? exceptId = null);

    /// <summary>Every appointment of the doctor on that day, with its patient and branch.</summary>
    Task<List<Appointment>> GetByDateAsync(int doctorId, DateOnly date);

    /// <summary>The highest queue number given out on that day, 0 when there is none.</summary>
    Task<int> GetLastQueueNumberAsync(int doctorId, DateOnly date);
}
