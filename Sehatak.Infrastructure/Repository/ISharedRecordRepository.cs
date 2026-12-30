using Sehatak.Core.Entities;
using Sehatak.Core.Models;

namespace Sehatak.Infrastructure.Repository;

/// <summary>
/// The only place that reads medical data of other doctors. The caller gives the patients: the doctor's own, and
/// those who GetConfirmedIdsAsync returns.
/// </summary>
public interface ISharedRecordRepository
{
    /// <summary>The patients of other doctors with the same mobile who have something to show.</summary>
    Task<List<SharedPersonModel>> GetPeopleAsync(Patient patient);

    /// <summary>Replaces the people that the doctor confirmed.</summary>
    Task SaveConfirmedAsync(Patient patient, List<int> otherPatientIds);

    /// <summary>Whom the doctor confirmed as this patient, while they still have the same mobile.</summary>
    Task<List<int>> GetConfirmedIdsAsync(Patient patient);

    /// <summary>Logs that the doctor opened the records of these patients of other doctors.</summary>
    Task LogViewsAsync(Patient patient, List<int> otherPatientIds);

    /// <summary>The ended visits, newest first.</summary>
    Task<List<SharedVisitModel>> GetVisitsAsync(List<int> patientIds);

    Task<List<SharedDocumentModel>> GetDocumentsAsync(List<int> patientIds);

    /// <summary>The doctor whose folder holds a prescription photo of these patients.</summary>
    Task<int?> FindPhotoOwnerAsync(List<int> patientIds, string fileName);

    /// <summary>The doctor whose folder holds a document file of these patients.</summary>
    Task<int?> FindDocumentOwnerAsync(List<int> patientIds, string fileName);

    Task<SpecialtyNameModel> GetSpecialtyAsync(int doctorId);

    /// <summary>In the order of the ids.</summary>
    Task<List<string>> GetDoctorNamesAsync(List<int> doctorIds);
}
