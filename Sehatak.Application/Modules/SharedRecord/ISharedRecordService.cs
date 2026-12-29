using Sehatak.Application.Modules.Files;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.SharedRecord;

/// <summary>What a patient of the doctor has with other doctors on the platform. It is only read.</summary>
public interface ISharedRecordService
{
    /// <summary>Patients of other doctors with the same mobile. The doctor says which of them are the same person.</summary>
    Task<List<SharedPersonModel>> GetPeopleAsync(int patientId);

    Task ConfirmPeopleAsync(int patientId, List<int> otherPatientIds);

    /// <summary>The visits and documents of the confirmed people. Each call is logged.</summary>
    Task<SharedRecordModel> OpenAsync(int doctorId, int patientId);

    Task<StoredFile?> OpenPhotoAsync(int patientId, string fileName);

    Task<StoredFile?> OpenDocumentFileAsync(int patientId, string fileName);
}
