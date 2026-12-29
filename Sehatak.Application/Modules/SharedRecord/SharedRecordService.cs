using Microsoft.Extensions.Configuration;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.SharedRecord;

public class SharedRecordService(
    ISharedRecordRepository repository,
    IGenericRepository<Core.Entities.Patient> patientRepository,
    IClinicFileService files,
    IConfiguration configuration) : ISharedRecordService
{
    // Off unless the server's settings turn it on, because anyone can sign up as a doctor today
    private bool IsEnabled => configuration.GetValue<bool>("SharedRecords:Enabled");

    public async Task<List<SharedPersonModel>> GetPeopleAsync(int patientId)
    {
        var patient = await GetPatientAsync(patientId);
        return IsEnabled ? await repository.GetPeopleAsync(patient) : [];
    }

    public async Task ConfirmPeopleAsync(int patientId, List<int> otherPatientIds)
    {
        var people = await GetPeopleAsync(patientId);
        if (otherPatientIds.Except(people.Select(p => p.PatientId)).Any())
            throw new BusinessValidationException("Choose from the people with the same mobile.", "PATIENT.NOT_SAME_MOBILE");

        await repository.SaveConfirmedAsync(await GetPatientAsync(patientId), otherPatientIds.Distinct().ToList());
    }

    public async Task<SharedRecordModel> OpenAsync(int doctorId, int patientId)
    {
        var patient = await GetPatientAsync(patientId);
        var record = IsEnabled ? await repository.OpenAsync(patient) : new SharedRecordModel();
        record.OwnSpecialty = await repository.GetSpecialtyAsync(doctorId);
        return record;
    }

    public async Task<StoredFile?> OpenPhotoAsync(int patientId, string fileName)
    {
        var patient = await GetPatientAsync(patientId);
        var owner = IsEnabled ? await repository.FindPhotoOwnerAsync(patient, fileName) : null;
        return owner == null ? null : files.Open(ClinicFolders.Medical, owner.Value, fileName);
    }

    public async Task<StoredFile?> OpenDocumentFileAsync(int patientId, string fileName)
    {
        var patient = await GetPatientAsync(patientId);
        var owner = IsEnabled ? await repository.FindDocumentOwnerAsync(patient, fileName) : null;
        return owner == null ? null : files.Open(ClinicFolders.Documents, owner.Value, fileName);
    }

    // Finds only the patients of the signed-in doctor
    private async Task<Core.Entities.Patient> GetPatientAsync(int patientId) =>
        await patientRepository.FirstOrDefaultAsync(p => p.Id == patientId) ?? throw new NotFoundException("Patient", patientId);
}
