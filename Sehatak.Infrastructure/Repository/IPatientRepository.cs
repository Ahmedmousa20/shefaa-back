using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;

namespace Sehatak.Infrastructure.Repository;

/// <param name="VisitsCount">Appointments that ended with a completed examination.</param>
/// <param name="LastBookingDate">Day of the latest appointment that wasn't cancelled.</param>
public record PatientWithStats(Patient Patient, int VisitsCount, DateOnly? LastBookingDate);

public interface IPatientRepository : IGenericRepository<Patient>
{
    /// <summary>One page with chronic diseases and statistics, the newest patient first.</summary>
    Task<(List<PatientWithStats> Items, int Total)> SearchAsync(PatientFilterParams filter, int pageNumber, int pageSize);

    Task<PatientWithStats?> GetWithStatsAsync(int id);

    /// <summary>The patient to edit, with the chronic diseases.</summary>
    Task<Patient?> GetForUpdateAsync(int id);
}
