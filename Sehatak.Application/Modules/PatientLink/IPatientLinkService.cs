using Sehatak.Application.Modules.Files;
using Sehatak.Core.Models.Public;

namespace Sehatak.Application.Modules.PatientLink;

/// <summary>The QR code of a patient, and the page that it opens.</summary>
public interface IPatientLinkService
{
    /// <summary>The token of the patient's link. The first call makes it.</summary>
    Task<string> GetTokenAsync(int doctorId, int patientId);

    /// <summary>Makes a new token. Every code printed before stops working.</summary>
    Task<string> RegenerateAsync(int doctorId, int patientId);

    Task<PublicPatientRecordModel> OpenAsync(string token);

    Task<StoredFile?> OpenPhotoAsync(string token, string fileName);

    Task<StoredFile?> OpenDocumentFileAsync(string token, string fileName);
}
