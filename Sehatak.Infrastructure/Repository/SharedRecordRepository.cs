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

    public async Task<SharedRecordModel> OpenAsync(Patient patient)
    {
        var people = await Confirmed(patient).Select(p => p.Id).ToListAsync();
        if (people.Count == 0) return new SharedRecordModel();

        // Logged first, so that nothing is shown without it
        context.AddRange(people.Select(id => new SharedRecordView
        {
            FkDoctorId = patient.FkDoctorId, PatientId = patient.Id, OtherPatientId = id
        }));
        await context.SaveChangesAsync();

        return new SharedRecordModel
        {
            Visits = await SharedVisits()
                .Where(v => people.Contains(v.FkPatientId))
                .OrderByDescending(v => v.VisitDate)
                .Select(v => new SharedVisitModel
                {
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
                .ToListAsync(),
            Documents = await SharedDocuments()
                .Where(d => people.Contains(d.FkPatientId))
                .OrderByDescending(d => d.DocumentDate)
                .Select(d => new SharedDocumentModel
                {
                    Id = d.Id,
                    FkAppointmentId = d.FkAppointmentId,
                    Specialty = new SpecialtyNameModel { Id = d.Doctor!.FkSpecialtyId, Name = d.Doctor.Specialty!.Name, NameAr = d.Doctor.Specialty.NameAr },
                    DocumentType = (MedicalDocumentType)d.DocumentType,
                    Title = d.Title,
                    DocumentDate = d.DocumentDate,
                    Notes = d.Notes,
                    Files = d.Files
                })
                .ToListAsync()
        };
    }

    public Task<int?> FindPhotoOwnerAsync(Patient patient, string fileName) =>
        SharedVisits()
            .Where(v => Confirmed(patient).Any(p => p.Id == v.FkPatientId) && v.Prescriptions.Any(p => p.Photos.Contains(fileName)))
            .Select(v => (int?)v.FkDoctorId)
            .FirstOrDefaultAsync();

    public Task<int?> FindDocumentOwnerAsync(Patient patient, string fileName) =>
        SharedDocuments()
            .Where(d => Confirmed(patient).Any(p => p.Id == d.FkPatientId) && d.Files.Contains(fileName))
            .Select(d => (int?)d.FkDoctorId)
            .FirstOrDefaultAsync();

    public Task<SpecialtyNameModel> GetSpecialtyAsync(int doctorId) =>
        context.Doctors
            .Where(d => d.Id == doctorId)
            .Select(d => new SpecialtyNameModel { Id = d.FkSpecialtyId, Name = d.Specialty!.Name, NameAr = d.Specialty.NameAr })
            .FirstAsync();

    // IgnoreQueryFilters turns off every filter of the whole query it is in, so each condition is written here.

    private IQueryable<Patient> SameMobile(Patient patient) =>
        context.Patients.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.Mobile == patient.Mobile && p.FkDoctorId != patient.FkDoctorId);

    private IQueryable<Patient> Confirmed(Patient patient) =>
        SameMobile(patient).Where(p => context.SharedRecordLinks.Any(l => l.FkPatientId == patient.Id && l.OtherPatientId == p.Id));

    // The other doctor is still writing a visit until it ends
    private IQueryable<Visit> SharedVisits() =>
        context.Visits.IgnoreQueryFilters().AsNoTracking().Where(v => v.Appointment!.Status == Completed);

    private IQueryable<MedicalDocument> SharedDocuments() =>
        context.MedicalDocuments.IgnoreQueryFilters().AsNoTracking().Where(d => d.DeletedAt == null);
}
