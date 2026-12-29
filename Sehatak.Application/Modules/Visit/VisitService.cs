using AutoMapper;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Appointment;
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

    private readonly IAppointmentRepository _appointmentRepo;
    private readonly IAppointmentService _appointmentService;
    private readonly IUnitOfWork _unitOfWork;

    public VisitService(
        IVisitRepository repository,
        IAppointmentRepository appointmentRepo,
        IAppointmentService appointmentService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _appointmentRepo = appointmentRepo;
        _appointmentService = appointmentService;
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
        var content = Clean(model.Prescription?.Content);
        if (notes == null && content == null)
            throw new BusinessValidationException("Write the notes or a prescription.", "VISIT.EMPTY");

        var branding = model.Prescription?.BrandingType ?? PrescriptionBranding.Doctor;
        if (!Enum.IsDefined(branding))
            throw new BusinessValidationException("Unknown prescription branding.");

        var appointmentId = model.FkAppointmentId ?? 0;
        var appointment = await _appointmentRepo.FirstOrDefaultAsync(a => a.Id == appointmentId)
            ?? throw new NotFoundException("Appointment", appointmentId);
        if ((AppointmentStatus)appointment.Status is not (AppointmentStatus.WithDoctor or AppointmentStatus.Completed))
            throw new BusinessValidationException("The examination hasn't started yet.", "VISIT.NOT_STARTED");

        // The lock keeps two saves of the same appointment from adding two visits or two follow-ups
        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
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

            stored.Notes = notes;
            SetPrescription(stored, content, branding);
            await _repository.SaveChangesAsync();

            var followUp = await _appointmentService.SaveFollowUpAsync(appointment, model.FollowUp);
            var saved = _mapper.Map<VisitModel>(stored);
            saved.FollowUp = followUp;
            return saved;
        }, $"visit:{appointmentId}");
    }

    // One prescription for each visit; clearing its text removes it
    private static void SetPrescription(Core.Entities.Visit visit, string? content, PrescriptionBranding branding)
    {
        var prescription = visit.Prescriptions.MaxBy(p => p.Id);
        if (content == null)
        {
            if (prescription != null) visit.Prescriptions.Remove(prescription);
            return;
        }

        if (prescription == null)
        {
            prescription = new Core.Entities.Prescription { FkPatientId = visit.FkPatientId, FkDoctorId = visit.FkDoctorId };
            visit.Prescriptions.Add(prescription);
        }

        prescription.Content = content;
        prescription.BrandingType = (int)branding;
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
