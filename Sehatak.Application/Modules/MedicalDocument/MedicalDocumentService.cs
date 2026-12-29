using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.Common;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.MedicalDocument;

public class MedicalDocumentService(
    IGenericRepository<Core.Entities.MedicalDocument> repository,
    IGenericRepository<Core.Entities.Patient> patientRepository,
    IGenericRepository<Core.Entities.Appointment> appointmentRepository,
    IClinicFileService files,
    IMapper mapper) : IMedicalDocumentService
{
    private const int MaxTitleLength = 200;
    private const int MaxNotesLength = 500;
    private const int MaxFiles = 10;

    public async Task<List<MedicalDocumentModel>> GetByPatientAsync(int patientId)
    {
        var documents = await repository.GetAll().AsNoTracking()
            .Where(d => d.FkPatientId == patientId)
            .Include(d => d.Assistant)
            .OrderByDescending(d => d.DocumentDate).ThenByDescending(d => d.Id)
            .ToListAsync();
        return mapper.Map<List<MedicalDocumentModel>>(documents);
    }

    public async Task<MedicalDocumentModel> AddAsync(int doctorId, int? assistantId, MedicalDocumentModel model)
    {
        await CheckAsync(doctorId, model);

        var document = new Core.Entities.MedicalDocument { FkDoctorId = doctorId, FkPatientId = model.FkPatientId, FkAssistantId = assistantId };
        CopyFields(model, document);
        await repository.AddAsync(document);
        await repository.SaveChangesAsync();
        return mapper.Map<MedicalDocumentModel>(document);
    }

    public async Task<MedicalDocumentModel> UpdateAsync(int doctorId, int id, MedicalDocumentModel model)
    {
        var document = await repository.FirstOrDefaultAsync(d => d.Id == id) ?? throw new NotFoundException("Document", id);
        // A document stays with its patient
        model.FkPatientId = document.FkPatientId;
        await CheckAsync(doctorId, model);

        CopyFields(model, document);
        repository.Update(document);
        await repository.SaveChangesAsync();
        return mapper.Map<MedicalDocumentModel>(document);
    }

    public async Task DeleteAsync(int id)
    {
        var document = await repository.FirstOrDefaultAsync(d => d.Id == id) ?? throw new NotFoundException("Document", id);
        document.DeletedAt = DateTime.UtcNow;
        repository.Update(document);
        await repository.SaveChangesAsync();
    }

    private async Task CheckAsync(int doctorId, MedicalDocumentModel model)
    {
        var title = model.Title.Trim();
        if (title.Length is 0 or > MaxTitleLength || model.Notes?.Trim().Length > MaxNotesLength)
            throw new BusinessValidationException(
                $"The title is required, up to {MaxTitleLength} characters, and the notes up to {MaxNotesLength}.", "DOCUMENT.INVALID_TEXT");
        if (!Enum.IsDefined(model.DocumentType))
            throw new BusinessValidationException("Unknown document type.");
        if (model.DocumentDate > ClinicClock.Today || model.DocumentDate.Year < 1900)
            throw new BusinessValidationException("Choose a valid day, up to today.", "COMMON.INVALID_DATE");
        if (model.Files.Count is 0 or > MaxFiles)
            throw new BusinessValidationException($"Add from 1 to {MaxFiles} files.", "DOCUMENT.FILES_COUNT");
        if (model.Files.Any(name => !files.Exists(ClinicFolders.Documents, doctorId, name)))
            throw new BusinessValidationException("Attach the file again.", "FILE.NOT_FOUND");

        // Both lookups see only the rows of this clinic
        if (!await patientRepository.AnyAsync(p => p.Id == model.FkPatientId))
            throw new NotFoundException("Patient", model.FkPatientId);
        if (model.FkAppointmentId != null
            && !await appointmentRepository.AnyAsync(a => a.Id == model.FkAppointmentId && a.FkPatientId == model.FkPatientId))
            throw new NotFoundException("Appointment", model.FkAppointmentId);
    }

    private static void CopyFields(MedicalDocumentModel model, Core.Entities.MedicalDocument document)
    {
        document.FkAppointmentId = model.FkAppointmentId;
        document.DocumentType = (int)model.DocumentType;
        document.Title = model.Title.Trim();
        document.DocumentDate = model.DocumentDate;
        document.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
        document.Files = model.Files;
    }
}
