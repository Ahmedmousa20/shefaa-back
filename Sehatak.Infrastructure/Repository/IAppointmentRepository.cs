using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;

namespace Sehatak.Infrastructure.Repository;

public interface IAppointmentRepository : IGenericRepository<Appointment>
{
    /// <summary>Appointments that hold a time in the branch on that day (cancelled and no-show ones don't).</summary>
    Task<List<Appointment>> GetReservedAsync(int branchId, DateOnly date, int? exceptId = null);

    /// <summary>The online bookings of that day without a time that weren't cancelled.</summary>
    Task<int> CountOnlineWithoutTimeAsync(int branchId, DateOnly date);

    /// <summary>The online bookings of a mobile with that doctor that are still to come.</summary>
    Task<int> CountComingOnlineAsync(int doctorId, string mobile, DateOnly fromDate);

    /// <summary>Every appointment of the doctor on that day, with its patient and branch.</summary>
    Task<List<Appointment>> GetByDateAsync(int doctorId, DateOnly date);

    /// <summary>One page by day, and inside a day in queue order: with the doctor, urgent, arrived, expected, then closed.</summary>
    Task<(List<Appointment> Items, int Total)> SearchAsync(AppointmentFilterParams filter, int pageNumber, int pageSize);

    /// <summary>The follow-up set during that appointment, to be changed. A cancelled or missed one doesn't count.</summary>
    Task<Appointment?> GetFollowUpAsync(int sourceAppointmentId);

    /// <summary>The highest queue number given out on that day, 0 when there is none.</summary>
    Task<int> GetLastQueueNumberAsync(int doctorId, DateOnly date);

    /// <summary>The name of the patient who is with the doctor, from that day on. Null when there is none.</summary>
    Task<string?> GetPatientInExamAsync(int doctorId, DateOnly fromDate);
}
