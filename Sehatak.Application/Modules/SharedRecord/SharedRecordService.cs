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

    public async Task<List<int>> GetConfirmedIdsAsync(Core.Entities.Patient patient) =>
        IsEnabled ? await repository.GetConfirmedIdsAsync(patient) : [];

    public async Task ConfirmPeopleAsync(int patientId, List<int> otherPatientIds)
    {
        var people = await GetPeopleAsync(patientId);
        if (otherPatientIds.Except(people.Select(p => p.PatientId)).Any())
            throw new BusinessValidationException("Choose from the people with the same mobile.", "PATIENT.NOT_SAME_MOBILE");

        await repository.SaveConfirmedAsync(await GetPatientAsync(patientId), otherPatientIds.Distinct().ToList());
    }

    public async Task<SharedRecordModel> OpenAsync(int doctorId, int patientId, bool withDoctorNames)
    {
        var patient = await GetPatientAsync(patientId);
        var people = await GetConfirmedIdsAsync(patient);
        // Logged first, so that nothing is shown without it
        await repository.LogViewsAsync(patient, people);

        var visits = await repository.GetVisitsAsync(people);
        var documents = await repository.GetDocumentsAsync(people);
        List<SharedEntryModel> entries = [.. visits, .. documents];
        var doctorIds = entries.Select(e => e.FkDoctorId).Distinct().ToList();
        entries.ForEach(e => e.DoctorNumber = doctorIds.IndexOf(e.FkDoctorId) + 1);

        return new SharedRecordModel
        {
            OwnSpecialty = await repository.GetSpecialtyAsync(doctorId),
            DoctorNames = withDoctorNames ? await repository.GetDoctorNamesAsync(doctorIds) : null,
            Visits = visits,
            Documents = documents
        };
    }

    public async Task<StoredFile?> OpenPhotoAsync(int patientId, string fileName)
    {
        var people = await GetConfirmedIdsAsync(await GetPatientAsync(patientId));
        var owner = await repository.FindPhotoOwnerAsync(people, fileName);
        return owner == null ? null : await files.OpenAsync(ClinicFolders.Medical, owner.Value, fileName);
    }

    public async Task<StoredFile?> OpenDocumentFileAsync(int patientId, string fileName)
    {
        var people = await GetConfirmedIdsAsync(await GetPatientAsync(patientId));
        var owner = await repository.FindDocumentOwnerAsync(people, fileName);
        return owner == null ? null : await files.OpenAsync(ClinicFolders.Documents, owner.Value, fileName);
    }

    // Finds only the patients of the signed-in doctor
    private async Task<Core.Entities.Patient> GetPatientAsync(int patientId) =>
        await patientRepository.FirstOrDefaultAsync(p => p.Id == patientId) ?? throw new NotFoundException("Patient", patientId);
}
