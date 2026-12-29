using AutoMapper;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Appointment;
using Sehatak.Application.Modules.Drug;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.Prescription;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Visit;

public class VisitService : GenericService<Core.Entities.Visit, VisitModel, IVisitRepository, BaseFilterParams>, IVisitService
{
    private const int MaxTextLength = 5000;
    private const int MaxRequests = 50;
    private const int MaxRequestLength = 200;

    private readonly IAppointmentRepository _appointmentRepo;
    private readonly IAppointmentService _appointmentService;
    private readonly IDrugService _drugService;
    private readonly IClinicFileService _files;
    private readonly IUnitOfWork _unitOfWork;

    public VisitService(
        IVisitRepository repository,
        IAppointmentRepository appointmentRepo,
        IAppointmentService appointmentService,
        IDrugService drugService,
        IClinicFileService files,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _appointmentRepo = appointmentRepo;
        _appointmentService = appointmentService;
        _drugService = drugService;
        _files = files;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<VisitModel>> GetByPatientIdAsync(int patientId) =>
        _mapper.Map<IEnumerable<VisitModel>>(await _repository.GetByPatientAsync(patientId));

    public override async Task<VisitModel?> GetByIdAsync(int id) =>
        _mapper.Map<VisitModel>(await _repository.GetDetailsAsync(id) ?? throw new NotFoundException("Visit", id));

    public override async Task<ApiResponse<VisitModel>> AddAsync(VisitModel dto) =>
        ApiResponse<VisitModel>.Success(await SaveAsync(dto));

    public override async Task<ApiResponse<VisitModel>> UpdateAsync(VisitModel dto) =>
        ApiResponse<VisitModel>.Success(await SaveAsync(dto));

    public async Task<VisitModel> SaveAsync(VisitModel model)
    {
        var notes = Clean(model.Notes);
        var requests = CleanRequests(model.Requests);
        if (notes == null && requests.Count == 0 && model.Prescription == null)
            throw new BusinessValidationException("Write the notes, a prescription or a request.", "VISIT.EMPTY");

        if (model.Prescription != null)
        {
            if (!Enum.IsDefined(model.Prescription.BrandingType))
                throw new BusinessValidationException("Unknown prescription branding.");
            PrescriptionRules.Validate(model.Prescription);
        }

        var appointmentId = model.FkAppointmentId ?? 0;
        var appointment = await _appointmentRepo.FirstOrDefaultAsync(a => a.Id == appointmentId)
            ?? throw new NotFoundException("Appointment", appointmentId);
        if ((AppointmentStatus)appointment.Status is not (AppointmentStatus.WithDoctor or AppointmentStatus.Completed))
            throw new BusinessValidationException("The examination hasn't started yet.", "VISIT.NOT_STARTED");
        if (model.Prescription?.Photos.Any(name => !_files.Exists(ClinicFolders.Medical, appointment.FkDoctorId, name)) == true)
            throw new BusinessValidationException("Attach the file again.", "FILE.NOT_FOUND");

        var visitEnded = (AppointmentStatus)appointment.Status == AppointmentStatus.Completed;
        List<string> oldPhotos = [];

        // The lock keeps two saves of the same appointment from adding two visits or two follow-ups
        var saved = await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var stored = await _repository.GetByAppointmentAsync(appointmentId);
            if (stored == null)
            {
                stored = new Core.Entities.Visit
                {
                    FkAppointmentId = appointmentId,
                    FkPatientId = appointment.FkPatientId,
                    FkDoctorId = appointment.FkDoctorId,
                    // Noon is the same day in Cairo and in UTC
                    VisitDate = appointment.AppointmentDate.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc)
                };
                await _repository.AddAsync(stored);
            }

            oldPhotos = stored.Prescriptions.MaxBy(p => p.Id)?.Photos ?? [];
            stored.Notes = notes;
            SetRequests(stored, requests);
            await SetPrescriptionAsync(stored, model.Prescription, visitEnded);
            await _repository.SaveChangesAsync();

            var followUp = await _appointmentService.SaveFollowUpAsync(appointment, model.FollowUp);
            var result = _mapper.Map<VisitModel>(stored);
            result.FollowUp = followUp;
            return result;
        }, $"visit:{appointmentId}");

        // After the end of the visit a removed photo stays, because the log of changes shows it
        if (!visitEnded)
        {
            foreach (var name in oldPhotos.Except(model.Prescription?.Photos ?? []))
                _files.Delete(ClinicFolders.Medical, appointment.FkDoctorId, name);
        }
        return saved;
    }

    // One prescription for each visit; saving the visit without it removes it
    private async Task SetPrescriptionAsync(Core.Entities.Visit visit, PrescriptionModel? model, bool visitEnded)
    {
        var prescription = visit.Prescriptions.MaxBy(p => p.Id);
        if (model == null)
        {
            // An old prescription, written as text, can't be changed here
            if (prescription == null || prescription.Content != null) return;
            if (visitEnded)
                throw new BusinessValidationException(
                    "A prescription can't be removed after the visit has ended.", "PRESCRIPTION.CANNOT_REMOVE");
            visit.Prescriptions.Remove(prescription);
            return;
        }

        if (prescription == null)
        {
            prescription = new Core.Entities.Prescription { FkPatientId = visit.FkPatientId, FkDoctorId = visit.FkDoctorId };
            visit.Prescriptions.Add(prescription);
        }

        // A typed name joins the doctor's own drugs, to be suggested next time
        foreach (var item in model.Items.Where(i => i.FkDrugId == null))
            item.FkDrugId = await _drugService.GetOrAddOwnAsync(item.DrugName, visit.FkDoctorId);

        prescription.BrandingType = (int)model.BrandingType;
        PrescriptionRules.Update(prescription, model.Items, model.Photos, visitEnded);
    }

    private static void SetRequests(Core.Entities.Visit visit, List<VisitRequestModel> requests)
    {
        visit.Requests.Clear();
        foreach (var request in requests)
        {
            visit.Requests.Add(new VisitRequest
            {
                RequestType = (int)request.RequestType,
                Name = request.Name,
                SortOrder = visit.Requests.Count
            });
        }
    }

    private static List<VisitRequestModel> CleanRequests(List<VisitRequestModel> requests)
    {
        var cleaned = requests
            .Where(r => !string.IsNullOrWhiteSpace(r.Name))
            .Select(r => new VisitRequestModel { RequestType = r.RequestType, Name = r.Name.Trim() })
            .DistinctBy(r => (r.RequestType, r.Name))
            .ToList();

        if (cleaned.Any(r => !Enum.IsDefined(r.RequestType)))
            throw new BusinessValidationException("Unknown request type.");
        if (cleaned.Count > MaxRequests || cleaned.Any(r => r.Name.Length > MaxRequestLength))
            throw new BusinessValidationException(
                $"Up to {MaxRequests} requests of {MaxRequestLength} characters each.", "VISIT.REQUESTS_TOO_LONG");
        return cleaned;
    }

    private static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        return text.Length <= MaxTextLength
            ? text
            : throw new BusinessValidationException($"The text must be {MaxTextLength} characters or fewer.", "VISIT.TEXT_TOO_LONG");
    }
}
