using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.SharedRecord;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.PatientLink;

public class PatientLinkService(
    IGenericRepository<Core.Entities.PatientLink> repository,
    IGenericRepository<Core.Entities.Patient> patientRepository,
    ISharedRecordRepository records,
    ISharedRecordService sharedRecords,
    IClinicFileService files) : IPatientLinkService
{
    public async Task<string> GetTokenAsync(int doctorId, int patientId) =>
        (await repository.FirstOrDefaultAsync(l => l.FkPatientId == patientId))?.Token
        ?? await RegenerateAsync(doctorId, patientId);

    public async Task<string> RegenerateAsync(int doctorId, int patientId)
    {
        // Finds only the patients of the signed-in doctor
        if (!await patientRepository.AnyAsync(p => p.Id == patientId))
            throw new NotFoundException("Patient", patientId);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var link = await repository.FirstOrDefaultAsync(l => l.FkPatientId == patientId);
        if (link == null)
        {
            await repository.AddAsync(new Core.Entities.PatientLink { FkDoctorId = doctorId, FkPatientId = patientId, Token = token });
        }
        else
        {
            link.Token = token;
            repository.Update(link);
        }
        await repository.SaveChangesAsync();
        return token;
    }

    // Nobody is signed in below, so the rows are not limited to one doctor. Every read starts from the token.

    public async Task<PublicPatientRecordModel> OpenAsync(string token)
    {
        var people = await GetPeopleAsync(token);
        if (people.Count == 0) throw new NotFoundException("Record", "link");

        var record = new PublicPatientRecordModel { PatientName = people[0].Name };
        var patientIds = people.Select(p => p.Id).ToList();
        var visits = (await records.GetVisitsAsync(patientIds)).ToLookup(v => v.FkDoctorId);
        var documents = (await records.GetDocumentsAsync(patientIds)).ToLookup(d => d.FkDoctorId);
        foreach (var ofDoctor in people.GroupBy(p => p.FkDoctorId))
        {
            var specialty = ofDoctor.First().Doctor!.Specialty!;
            record.Doctors.Add(new PublicRecordDoctorModel
            {
                Id = ofDoctor.Key,
                Name = ofDoctor.First().Doctor!.DisplayName,
                Specialty = new SpecialtyNameModel { Id = specialty.Id, Name = specialty.Name, NameAr = specialty.NameAr },
                Visits = visits[ofDoctor.Key].ToList(),
                Documents = documents[ofDoctor.Key].ToList()
            });
        }

        // What a doctor writes for themselves stays with them
        foreach (var visit in record.Doctors.SelectMany(d => d.Visits)) visit.Notes = null;
        foreach (var document in record.Doctors.SelectMany(d => d.Documents)) document.Notes = null;
        return record;
    }

    public async Task<StoredFile?> OpenPhotoAsync(string token, string fileName)
    {
        var owner = await records.FindPhotoOwnerAsync(await GetPatientIdsAsync(token), fileName);
        return owner == null ? null : await files.OpenAsync(ClinicFolders.Medical, owner.Value, fileName);
    }

    public async Task<StoredFile?> OpenDocumentFileAsync(string token, string fileName)
    {
        var owner = await records.FindDocumentOwnerAsync(await GetPatientIdsAsync(token), fileName);
        return owner == null ? null : await files.OpenAsync(ClinicFolders.Documents, owner.Value, fileName);
    }

    private async Task<List<int>> GetPatientIdsAsync(string token) =>
        (await GetPeopleAsync(token)).Select(p => p.Id).ToList();

    /// <summary>
    /// The patient of the link first, then the same person with other doctors, as the doctor of the link confirmed.
    /// Only the patient of the link when its doctor has a sensitive specialty.
    /// Empty for a link that doesn't work, or when its doctor's account is stopped.
    /// </summary>
    private async Task<List<Core.Entities.Patient>> GetPeopleAsync(string token)
    {
        var patients = patientRepository.GetAll().AsNoTracking().Include(p => p.Doctor!.Specialty).Where(p => p.Doctor!.IsActive);
        var patientId = (await repository.FirstOrDefaultAsync(l => l.Token == token))?.FkPatientId;
        var patient = await patients.FirstOrDefaultAsync(p => p.Id == patientId);
        if (patient == null) return [];
        if (patient.Doctor!.Specialty!.IsSensitive) return [patient];

        var otherIds = await sharedRecords.GetConfirmedIdsAsync(patient);
        return [patient, .. await patients.Where(p => otherIds.Contains(p.Id)).OrderBy(p => p.Id).ToListAsync()];
    }
}
