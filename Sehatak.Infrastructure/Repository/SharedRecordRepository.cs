using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class SharedRecordRepository(ApplicationDbContext context) : ISharedRecordRepository
{
    private const int Completed = (int)AppointmentStatus.Completed;

    public Task<List<SharedPersonModel>> GetPeopleAsync(Patient patient) =>
        SameMobile(patient)
            .Where(p => SharedVisits().Any(v => v.FkPatientId == p.Id) || SharedDocuments().Any(d => d.FkPatientId == p.Id))
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new SharedPersonModel
            {
                PatientId = p.Id,
                Name = p.Name,
                Gender = (Gender?)p.Gender,
                BirthDate = p.BirthDate,
                IsConfirmed = context.SharedRecordLinks.Any(l => l.FkPatientId == patient.Id && l.OtherPatientId == p.Id)
            })
            .ToListAsync();

    public async Task SaveConfirmedAsync(Patient patient, List<int> otherPatientIds)
    {
        var saved = await context.SharedRecordLinks.Where(l => l.FkPatientId == patient.Id).ToListAsync();
        context.RemoveRange(saved.Where(l => !otherPatientIds.Contains(l.OtherPatientId)));
        context.AddRange(otherPatientIds
            .Except(saved.Select(l => l.OtherPatientId))
            .Select(id => new SharedRecordLink { FkDoctorId = patient.FkDoctorId, FkPatientId = patient.Id, OtherPatientId = id }));
        await context.SaveChangesAsync();
    }

    public Task<List<int>> GetConfirmedIdsAsync(Patient patient) =>
        SameMobile(patient)
            .Where(p => context.SharedRecordLinks.Any(l => l.FkPatientId == patient.Id && l.OtherPatientId == p.Id))
            .Select(p => p.Id)
            .ToListAsync();

    public Task LogViewsAsync(Patient patient, List<int> otherPatientIds)
    {
        context.AddRange(otherPatientIds.Select(id => new SharedRecordView
        {
            FkDoctorId = patient.FkDoctorId, PatientId = patient.Id, OtherPatientId = id
        }));
        return context.SaveChangesAsync();
    }

    public Task<List<SharedVisitModel>> GetVisitsAsync(List<int> patientIds) =>
        SharedVisits()
            .Where(v => patientIds.Contains(v.FkPatientId))
            .OrderByDescending(v => v.VisitDate)
            .Select(v => new SharedVisitModel
            {
                FkDoctorId = v.FkDoctorId,
                FkAppointmentId = v.FkAppointmentId!.Value,
                Specialty = new SpecialtyNameModel { Id = v.Doctor!.FkSpecialtyId, Name = v.Doctor.Specialty!.Name, NameAr = v.Doctor.Specialty.NameAr },
                VisitDate = v.VisitDate,
                VisitType = (VisitType)v.Appointment!.VisitType,
                Notes = v.Notes,
                Prescription = v.Prescriptions.OrderByDescending(p => p.Id)
                    .Select(p => new SharedPrescriptionModel
                    {
                        Content = p.Content,
                        Items = p.Items.OrderBy(i => i.SortOrder)
                            .Select(i => new SharedPrescriptionItemModel { DrugName = i.DrugNameSnapshot, Instructions = i.Instructions, Notes = i.Notes })
                            .ToList(),
                        Photos = p.Photos
                    })
                    .FirstOrDefault(),
                Requests = v.Requests.OrderBy(r => r.SortOrder)
                    .Select(r => new VisitRequestModel { RequestType = (VisitRequestType)r.RequestType, Name = r.Name })
                    .ToList()
            })
            .ToListAsync();

    public Task<List<SharedDocumentModel>> GetDocumentsAsync(List<int> patientIds) =>
        SharedDocuments()
            .Where(d => patientIds.Contains(d.FkPatientId))
            .OrderByDescending(d => d.DocumentDate)
            .Select(d => new SharedDocumentModel
            {
                Id = d.Id,
                FkDoctorId = d.FkDoctorId,
                FkAppointmentId = d.FkAppointmentId,
                Specialty = new SpecialtyNameModel { Id = d.Doctor!.FkSpecialtyId, Name = d.Doctor.Specialty!.Name, NameAr = d.Doctor.Specialty.NameAr },
                DocumentType = (MedicalDocumentType)d.DocumentType,
                Title = d.Title,
                DocumentDate = d.DocumentDate,
                Notes = d.Notes,
                Files = d.Files
            })
            .ToListAsync();

    public Task<int?> FindPhotoOwnerAsync(List<int> patientIds, string fileName) =>
        SharedVisits()
            .Where(v => patientIds.Contains(v.FkPatientId) && v.Prescriptions.Any(p => p.Photos.Contains(fileName)))
            .Select(v => (int?)v.FkDoctorId)
            .FirstOrDefaultAsync();

    public Task<int?> FindDocumentOwnerAsync(List<int> patientIds, string fileName) =>
        SharedDocuments()
            .Where(d => patientIds.Contains(d.FkPatientId) && d.Files.Contains(fileName))
            .Select(d => (int?)d.FkDoctorId)
            .FirstOrDefaultAsync();

    public Task<SpecialtyNameModel> GetSpecialtyAsync(int doctorId) =>
        context.Doctors
            .Where(d => d.Id == doctorId)
            .Select(d => new SpecialtyNameModel { Id = d.FkSpecialtyId, Name = d.Specialty!.Name, NameAr = d.Specialty.NameAr })
            .FirstAsync();

    public async Task<List<string>> GetDoctorNamesAsync(List<int> doctorIds)
    {
        var names = await context.Doctors.IgnoreQueryFilters()
            .Where(d => doctorIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.DisplayName);
        return doctorIds.Select(id => names[id]).ToList();
    }

    // IgnoreQueryFilters turns off every filter of the whole query it is in, so each condition is written here.

    // Everything from other doctors starts here: the question, the record, the printed file, the QR page and their files.
    // So a sensitive specialty is left out in this one place, and nothing says that it was.
    private IQueryable<Patient> SameMobile(Patient patient) =>
        context.Patients.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.Mobile == patient.Mobile && p.FkDoctorId != patient.FkDoctorId && !p.Doctor!.Specialty!.IsSensitive);

    // A doctor is still writing a visit until it ends
    private IQueryable<Visit> SharedVisits() =>
        context.Visits.IgnoreQueryFilters().AsNoTracking().Where(v => v.Appointment!.Status == Completed);

    private IQueryable<MedicalDocument> SharedDocuments() =>
        context.MedicalDocuments.IgnoreQueryFilters().AsNoTracking().Where(d => d.DeletedAt == null);
}
