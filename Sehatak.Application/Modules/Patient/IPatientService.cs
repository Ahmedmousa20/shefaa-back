using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.Patient;

public interface IPatientService : IGenericService<Core.Entities.Patient, PatientModel, PatientFilterParams>
{
    Task<ApiResponse<PatientModel>> CreateAsync(PatientModel model, int doctorId);
    Task<PatientModel> GetOrCreateByMobileAsync(string mobile, string name, int doctorId);
    Task UpdateChronicDiseasesAsync(int patientId, List<string> diseases);
    Task<IEnumerable<PatientModel>> GetByDoctorIdAsync(int doctorId);
}
