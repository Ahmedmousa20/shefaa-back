using Sehatak.Core.Entities;
using Sehatak.Core.Models;

namespace Sehatak.Infrastructure.Repository;

/// <summary>
/// The only place that reads medical data of other doctors. Everything starts from a patient of the signed-in
/// doctor, and reaches only patients of other doctors who have the same mobile now.
/// </summary>
public interface ISharedRecordRepository
{
    /// <summary>The patients with the same mobile who have something to show.</summary>
    Task<List<SharedPersonModel>> GetPeopleAsync(Patient patient);

    /// <summary>Replaces the people that the doctor confirmed.</summary>
    Task SaveConfirmedAsync(Patient patient, List<int> otherPatientIds);

    /// <summary>Reads the ended visits and the documents of the confirmed people, and logs that the doctor opened them.</summary>
    Task<SharedRecordModel> OpenAsync(Patient patient);

    /// <summary>The doctor whose folder holds a prescription photo of a confirmed person.</summary>
    Task<int?> FindPhotoOwnerAsync(Patient patient, string fileName);

    /// <summary>The doctor whose folder holds a document file of a confirmed person.</summary>
    Task<int?> FindDocumentOwnerAsync(Patient patient, string fileName);

    Task<SpecialtyNameModel> GetSpecialtyAsync(int doctorId);
}
