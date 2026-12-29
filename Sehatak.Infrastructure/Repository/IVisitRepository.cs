using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IVisitRepository : IGenericRepository<Visit>
{
    Task<List<Visit>> GetByPatientAsync(int patientId);

    /// <summary>With the patient, the doctor and the branch, as a printed prescription needs them.</summary>
    Task<Visit?> GetDetailsAsync(int id);

    /// <summary>The visit to edit, with its prescriptions.</summary>
    Task<Visit?> GetByAppointmentAsync(int appointmentId);
}
