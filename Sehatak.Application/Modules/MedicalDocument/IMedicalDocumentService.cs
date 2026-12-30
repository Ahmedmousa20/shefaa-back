using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.MedicalDocument;

public interface IMedicalDocumentService
{
    /// <summary>The documents of a patient, newest first.</summary>
    Task<List<MedicalDocumentModel>> GetByPatientAsync(int patientId);

    /// <param name="assistantId">The assistant who adds it, or null for the doctor.</param>
    Task<MedicalDocumentModel> AddAsync(int doctorId, int? assistantId, MedicalDocumentModel model);

    Task<MedicalDocumentModel> UpdateAsync(int doctorId, int id, MedicalDocumentModel model);

    Task DeleteAsync(int id);
}
