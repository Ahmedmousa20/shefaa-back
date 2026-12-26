using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Patient;

public interface IPatientService : IGenericService<Core.Entities.Patient, PatientModel, PatientFilterParams>
{
    Task<PatientModel> GetOrCreateByMobileAsync(string mobile, string name, int doctorId);
    Task UpdateChronicDiseasesAsync(int patientId, List<string> diseases);
    Task<IEnumerable<PatientModel>> GetByDoctorIdAsync(int doctorId);
}
