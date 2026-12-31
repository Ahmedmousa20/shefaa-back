using System.Globalization;
using AutoMapper;
using Sehatak.Application.Common;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.Patient;
using Sehatak.Application.Modules.Setting;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Appointment;

public class AppointmentService : GenericService<Core.Entities.Appointment, AppointmentModel, IAppointmentRepository, AppointmentFilterParams>, IAppointmentService
{
    private const int MaxClinicBookingDays = 365;
    private const int MaxNotesLength = 1000;

    private static readonly Dictionary<AppointmentStatus, AppointmentStatus[]> ValidTransitions = new()
    {
        [AppointmentStatus.Pending] = [AppointmentStatus.Confirmed, AppointmentStatus.Cancelled],
        [AppointmentStatus.Confirmed] = [AppointmentStatus.CheckedIn, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
        [AppointmentStatus.CheckedIn] = [AppointmentStatus.WithDoctor, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
        [AppointmentStatus.WithDoctor] = [AppointmentStatus.Completed],
    };

    private readonly IGenericRepository<Core.Entities.Branch> _branchRepo;
    private readonly IGenericRepository<WorkingDay> _workingDayRepo;
    private readonly IGenericRepository<Core.Entities.Doctor> _doctorRepo;
    private readonly IPatientService _patientService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IDoctorSettingService _settingService;
    private readonly IPaymentAttachmentService _attachmentService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly LimitOptions _limits;

    public AppointmentService(
        IAppointmentRepository repository,
        IGenericRepository<Core.Entities.Branch> branchRepo,
        IGenericRepository<WorkingDay> workingDayRepo,
        IGenericRepository<Core.Entities.Doctor> doctorRepo,
        IPatientService patientService,
        ISubscriptionService subscriptionService,
        IDoctorSettingService settingService,
        IPaymentAttachmentService attachmentService,
        IUnitOfWork unitOfWork,
        LimitOptions limits,
        IMapper mapper)
        : base(repository, mapper)
    {
        _branchRepo = branchRepo;
        _workingDayRepo = workingDayRepo;
        _doctorRepo = doctorRepo;
        _patientService = patientService;
        _subscriptionService = subscriptionService;
        _settingService = settingService;
        _attachmentService = attachmentService;
        _unitOfWork = unitOfWork;
        _limits = limits;
    }

    public override async Task<PaginatedResult<AppointmentModel>> GetAllWithPagingAsync(
        PagingAndSortingParams pagingParams, AppointmentFilterParams? filter = null)
    {
        var pageNumber = Math.Max(pagingParams.PageNumber, 1);
        var pageSize = Math.Clamp(pagingParams.PageSize, 1, 200);
        var (items, total) = await _repository.SearchAsync(filter ?? new AppointmentFilterParams(), pageNumber, pageSize);

        return new PaginatedResult<AppointmentModel>
        {
            List = _mapper.Map<List<AppointmentModel>>(items),
            PaginationInfo = new PagingInfo
            {
                CurrentPage = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize),
                TotalItems = total
            }
        };
    }

    // ── Queue ──

    public async Task<Dictionary<string, List<AppointmentModel>>> GetTodayQueueAsync(int doctorId)
    {
        var today = await _repository.GetByDateAsync(doctorId, ClinicClock.Today);

        List<AppointmentModel> Column(params AppointmentStatus[] statuses) =>
            _mapper.Map<List<AppointmentModel>>(today
                .Where(a => statuses.Contains((AppointmentStatus)a.Status))
                .OrderByDescending(a => a.IsUrgent)
                .ThenBy(a => a.QueueNumber)
                .ThenBy(a => a.TimeSlot ?? TimeOnly.MaxValue)
                .ThenBy(a => a.Id));

        return new Dictionary<string, List<AppointmentModel>>
        {
            ["withDoctor"] = Column(AppointmentStatus.WithDoctor),
            ["waiting"] = Column(AppointmentStatus.CheckedIn),
            ["expected"] = Column(AppointmentStatus.Confirmed, AppointmentStatus.Pending),
            ["completed"] = Column(AppointmentStatus.Completed)
        };
    }

    public async Task<WaitingScreenModel> GetWaitingScreenDataAsync(int doctorId)
    {
        var queue = await GetTodayQueueAsync(doctorId);
        var doctor = await _doctorRepo.GetByIdAsync(doctorId);

        return new WaitingScreenModel
        {
            DoctorName = doctor?.DisplayName,
            CurrentPatientName = queue["withDoctor"].FirstOrDefault()?.PatientName,
            CurrentQueueNumber = queue["withDoctor"].FirstOrDefault()?.QueueNumber,
            NextPatientName = queue["waiting"].FirstOrDefault()?.PatientName,
            NextQueueNumber = queue["waiting"].FirstOrDefault()?.QueueNumber,
            WaitingCount = queue["waiting"].Count
        };
    }

    public async Task<AppointmentModel> TransitionStatusAsync(int appointmentId, AppointmentStatus newStatus)
    {
        var appointment = await GetEntityAsync(appointmentId);
        var currentStatus = (AppointmentStatus)appointment.Status;

        if (!ValidTransitions.TryGetValue(currentStatus, out var allowed) || !allowed.Contains(newStatus))
            throw new BusinessValidationException(
                $"Cannot change an appointment from {currentStatus} to {newStatus}.", "BOOKING.INVALID_TRANSITION");

        if (newStatus is AppointmentStatus.CheckedIn or AppointmentStatus.NoShow
            && appointment.AppointmentDate > ClinicClock.Today)
            throw new BusinessValidationException("This appointment's day hasn't come yet.", "BOOKING.NOT_TODAY");

        if (newStatus == AppointmentStatus.CheckedIn)
        {
            EnsurePatientIsKnown(appointment);
            // Numbers follow the order of arrival. The lock keeps two arrivals from getting the same one.
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var last = await _repository.GetLastQueueNumberAsync(appointment.FkDoctorId, appointment.AppointmentDate);
                appointment.QueueNumber = last + 1;
                appointment.Status = (int)newStatus;
                return await _repository.SaveChangesAsync();
            }, $"queue:{appointment.FkDoctorId}:{appointment.AppointmentDate:yyyyMMdd}");
        }
        else if (newStatus == AppointmentStatus.WithDoctor)
        {
            // One patient at a time, in all the doctor's branches. The lock keeps two from going in together.
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                // A visit left open on an earlier day doesn't stop today's queue
                var patientInExam = await _repository.GetPatientInExamAsync(appointment.FkDoctorId, appointment.AppointmentDate);
                if (patientInExam != null) throw new PatientInExamException(patientInExam);

                appointment.Status = (int)newStatus;
                return await _repository.SaveChangesAsync();
            }, $"exam:{appointment.FkDoctorId}");
        }
        else
        {
            appointment.Status = (int)newStatus;
            await _repository.SaveChangesAsync();
        }

        return _mapper.Map<AppointmentModel>(appointment);
    }

    public async Task SetUrgentAsync(int appointmentId, bool isUrgent)
    {
        var appointment = await GetEntityAsync(appointmentId);
        if ((AppointmentStatus)appointment.Status is not
            (AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn))
            throw new BusinessValidationException(
                "Only an appointment that hasn't started can change its priority.", "BOOKING.INVALID_TRANSITION");

        appointment.IsUrgent = isUrgent;
        await _repository.SaveChangesAsync();
    }

    public async Task CollectFeeAsync(int appointmentId, CollectFeeModel model)
    {
        var appointment = await GetEntityAsync(appointmentId);
        if ((AppointmentStatus)appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
            throw new BusinessValidationException(
                "A cancelled or missed appointment has no fee to collect.", "BOOKING.INVALID_TRANSITION");

        // Already collected, maybe from another screen. The first record stays.
        if (appointment.PaymentStatus == (int)PaymentStatus.Paid) return;

        var method = model.PaymentMethod ?? (PaymentMethod)appointment.PaymentMethod;
        if (!Enum.IsDefined(method))
            throw new BusinessValidationException("Unknown payment method.");
        if (appointment.PaymentMethod != (int)method)
            EnsureAccepted(method, await _settingService.GetBookingSettingsAsync(appointment.FkDoctorId));

        appointment.PaymentMethod = (int)method;
        await SetPaymentStatusAsync(appointment, PaymentStatus.Paid, model.Attachment);
        await _repository.SaveChangesAsync();
    }

    public async Task<StoredFile?> OpenPaymentAttachmentAsync(int appointmentId)
    {
        var appointment = await GetEntityAsync(appointmentId);
        return await _attachmentService.OpenAsync(appointment.FkDoctorId, appointment.PaymentAttachment);
    }

    // ── Booking ──

    public async Task<List<string>> GetAvailableSlotsAsync(
        int branchId, DateOnly date, VisitType visitType, int doctorId, bool isOnline)
    {
        var branch = await GetBranchAsync(branchId, doctorId);
        if (!branch.IsActive || !await IsWithinWindowAsync(date, doctorId, isOnline)) return [];

        var workingDay = await GetWorkingDayAsync(branchId, date);
        if (workingDay == null) return [];

        var duration = GetDuration(branch, visitType);
        var reserved = await _repository.GetReservedAsync(branchId, date);

        return TimeSlotGenerator.Generate(workingDay.FromTime, workingDay.ToTime, duration)
            .Where(slot => !IsPast(date, slot) && !IsTaken(slot, duration, reserved))
            .Select(slot => slot.ToString("hh:mm tt", CultureInfo.InvariantCulture))
            .ToList();
    }

    public async Task<AppointmentModel> CreateBookingAsync(AppointmentModel model, int doctorId, bool isOnline)
    {
        ValidateRequest(model, isOnline);

        try
        {
            await _subscriptionService.EnsureActiveAsync(doctorId);

            var branch = await GetBranchAsync(model.FkBranchId, doctorId);
            var date = DateOnly.FromDateTime(model.AppointmentDate);

            return await _unitOfWork.ExecuteInTransactionAsync(
                () => BookAsync(model, branch, date, isOnline), BookingLock(branch.Id, date));
        }
        catch (PlanLimitExceededException) when (isOnline)
        {
            // The patient has no use for the clinic's plan details
            throw new BusinessValidationException(
                "This clinic isn't taking online bookings right now.", "BOOKING.NOT_AVAILABLE");
        }
    }

    private async Task<AppointmentModel> BookAsync(
        AppointmentModel model, Core.Entities.Branch branch, DateOnly date, bool isOnline)
    {
        var duration = GetDuration(branch, model.VisitType);
        var slot = ToSlot(model.TimeSlot);
        await EnsureCanBookAsync(branch, date, slot, duration, isOnline);
        if (isOnline && await _repository.CountComingOnlineAsync(branch.FkDoctorId, model.PatientMobile!, ClinicClock.Today) >= _limits.OnlineBookingsPerMobile)
            throw new ConflictException("This mobile has too many bookings. Call the clinic.", "BOOKING.TOO_MANY_FOR_MOBILE");

        var patient = await _patientService.GetOrCreateForBookingAsync(model, branch.FkDoctorId, isOnline);

        var settings = await _settingService.GetBookingSettingsAsync(branch.FkDoctorId);
        // The public page doesn't ask how the patient will pay at the clinic
        if (isOnline)
            model.PaymentMethod = settings.AcceptCash ? PaymentMethod.Cash : PaymentMethod.Electronic;
        else
            EnsureAccepted(model.PaymentMethod, settings);

        // A booking the clinic makes itself needs no approval
        var isConfirmed = !isOnline || settings.AutoConfirmOnline;

        var appointment = new Core.Entities.Appointment
        {
            FkPatientId = patient?.Id,
            BookedName = patient == null ? model.PatientName : null,
            BookedMobile = patient == null ? model.PatientMobile : null,
            BookedWhatsappOptIn = patient == null && model.WhatsappOptIn,
            FkBranchId = branch.Id,
            FkDoctorId = branch.FkDoctorId,
            AppointmentDate = date,
            TimeSlot = slot,
            DurationMinutes = duration,
            VisitType = (int)model.VisitType,
            BookingSource = (int)model.BookingSource,
            PaymentMethod = (int)model.PaymentMethod,
            Status = (int)(isConfirmed ? AppointmentStatus.Confirmed : AppointmentStatus.Pending),
            IsUrgent = !isOnline && model.IsUrgent,
            Notes = model.Notes,
            FeeAmount = GetFee(branch, model.VisitType)
        };
        await SetPaymentStatusAsync(appointment, isOnline ? PaymentStatus.Unpaid : model.PaymentStatus, model.PaymentAttachment);

        await _repository.AddAsync(appointment);
        await _repository.SaveChangesAsync();

        var result = _mapper.Map<AppointmentModel>(appointment);
        result.PatientName = patient?.Name ?? appointment.BookedName;
        result.BranchName = branch.Name;
        return result;
    }

    // The lock keeps two people who answer together from opening two files
    public Task ChoosePatientAsync(int appointmentId, ChoosePatientModel model) =>
        _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var appointment = await GetEntityAsync(appointmentId);
            if (appointment.FkPatientId != null)
                throw new ConflictException("The patient of this booking is already known.", "BOOKING.PATIENT_ALREADY_CHOSEN");

            var patient = await _patientService.GetOrCreateForBookingAsync(new AppointmentModel
            {
                FkPatientId = model.PatientId ?? 0,
                IsNewPatient = model.PatientId == null,
                PatientName = appointment.BookedName,
                PatientMobile = appointment.BookedMobile,
                WhatsappOptIn = appointment.BookedWhatsappOptIn
            }, appointment.FkDoctorId, isOnline: false);

            appointment.FkPatientId = patient!.Id;
            return await _repository.SaveChangesAsync();
        }, $"choose-patient:{appointmentId}");

    public async Task ChangePatientAsync(int appointmentId, ChangePatientModel model)
    {
        var chosen = new AppointmentModel
        {
            FkPatientId = model.PatientId ?? 0,
            IsNewPatient = model.PatientId == null,
            PatientName = model.PatientName,
            PatientMobile = model.PatientMobile
        };
        if (model.PatientId == null) CleanPatient(chosen);

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var appointment = await GetEntityAsync(appointmentId);
            // After that, the visit and the prescription are in the patient's file
            if ((AppointmentStatus)appointment.Status is not
                (AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn))
                throw new BusinessValidationException(
                    "The patient can only be changed before the examination.", "BOOKING.CANNOT_CHANGE_PATIENT");
            if (appointment.FkSourceAppointmentId != null)
                throw new BusinessValidationException(
                    "This follow-up belongs to an earlier visit of the same patient.", "BOOKING.FOLLOW_UP_PATIENT");

            var patient = await _patientService.GetOrCreateForBookingAsync(chosen, appointment.FkDoctorId, isOnline: false);
            appointment.FkPatientId = patient!.Id;
            return await _repository.SaveChangesAsync();
        }, $"choose-patient:{appointmentId}");
    }

    /// <summary>
    /// Edits the details, or moves the appointment to another day or time. The status only changes through
    /// TransitionStatusAsync, so a status in the request is ignored.
    /// </summary>
    public override async Task<ApiResponse<AppointmentModel>> UpdateAsync(AppointmentModel dto)
    {
        EnsureDefined(dto);

        var appointment = await GetEntityAsync(dto.Id);
        var branch = await GetBranchAsync(dto.FkBranchId, appointment.FkDoctorId);
        var date = DateOnly.FromDateTime(dto.AppointmentDate);
        var slot = ToSlot(dto.TimeSlot);
        var visitTypeChanged = appointment.VisitType != (int)dto.VisitType;
        // An appointment keeps a method the clinic has turned off since
        if (appointment.PaymentMethod != (int)dto.PaymentMethod)
            EnsureAccepted(dto.PaymentMethod, await _settingService.GetBookingSettingsAsync(appointment.FkDoctorId));

        var oldAttachment = appointment.PaymentAttachment;
        var isMoved = appointment.FkBranchId != branch.Id
            || appointment.AppointmentDate != date
            || appointment.TimeSlot != slot;

        if (isMoved || visitTypeChanged)
        {
            if ((AppointmentStatus)appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
                throw new BusinessValidationException(
                    "Only a pending or confirmed appointment can be moved.", "BOOKING.CANNOT_RESCHEDULE");

            var feeFollowsBranch = appointment.PaymentStatus == (int)PaymentStatus.Unpaid;
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var duration = GetDuration(branch, dto.VisitType);
                if (isMoved || slot != null)
                    await EnsureCanBookAsync(branch, date, slot, duration, isOnline: false, appointment.Id);

                appointment.FkBranchId = branch.Id;
                appointment.AppointmentDate = date;
                appointment.TimeSlot = slot;
                appointment.DurationMinutes = duration;
                appointment.VisitType = (int)dto.VisitType;
                if (feeFollowsBranch) appointment.FeeAmount = GetFee(branch, dto.VisitType);

                await ApplyDetailsAsync(appointment, dto);
                return await _repository.SaveChangesAsync();
            }, BookingLock(branch.Id, date));
        }
        else
        {
            await ApplyDetailsAsync(appointment, dto);
            await _repository.SaveChangesAsync();
        }

        if (appointment.PaymentAttachment != oldAttachment)
            await _attachmentService.DeleteAsync(appointment.FkDoctorId, oldAttachment);

        return ApiResponse<AppointmentModel>.Success(_mapper.Map<AppointmentModel>(appointment));
    }

    public async Task<AppointmentModel?> SaveFollowUpAsync(Core.Entities.Appointment examined, AppointmentModel? model)
    {
        var stored = await _repository.GetFollowUpAsync(examined.Id);
        var isOpen = stored == null || (AppointmentStatus)stored.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed;

        if (model == null)
        {
            // One that the patient already came for stays as it is
            if (!isOpen) return _mapper.Map<AppointmentModel>(stored);
            if (stored != null) await TransitionStatusAsync(stored.Id, AppointmentStatus.Cancelled);
            return null;
        }

        var branch = await GetBranchAsync(model.FkBranchId, examined.FkDoctorId);
        var date = DateOnly.FromDateTime(model.AppointmentDate);
        var slot = ToSlot(model.TimeSlot);

        // Not checked again when only the notes changed, because its time may have passed since
        if (stored == null || stored.FkBranchId != branch.Id || stored.AppointmentDate != date || stored.TimeSlot != slot)
        {
            if (!isOpen)
                throw new BusinessValidationException(
                    "Only a pending or confirmed appointment can be moved.", "BOOKING.CANNOT_RESCHEDULE");
            if (stored == null) await _subscriptionService.EnsureActiveAsync(examined.FkDoctorId);
            stored = await BookFollowUpAsync(stored, examined, branch, date, slot);
        }

        var result = _mapper.Map<AppointmentModel>(stored);
        result.BranchName = branch.Name;
        return result;
    }

    private Task<Core.Entities.Appointment> BookFollowUpAsync(
        Core.Entities.Appointment? stored, Core.Entities.Appointment examined, Core.Entities.Branch branch, DateOnly date, TimeOnly? slot) =>
        _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var duration = GetDuration(branch, VisitType.FollowUp);
            await EnsureCanBookAsync(branch, date, slot, duration, isOnline: false, stored?.Id);

            var followUp = stored;
            if (followUp == null)
            {
                var settings = await _settingService.GetBookingSettingsAsync(examined.FkDoctorId);
                followUp = new Core.Entities.Appointment
                {
                    FkSourceAppointmentId = examined.Id,
                    FkPatientId = examined.FkPatientId,
                    FkDoctorId = examined.FkDoctorId,
                    VisitType = (int)VisitType.FollowUp,
                    BookingSource = (int)BookingSource.WalkIn,
                    PaymentMethod = (int)(settings.AcceptCash ? PaymentMethod.Cash : PaymentMethod.Electronic),
                    PaymentStatus = (int)PaymentStatus.Unpaid,
                    Status = (int)AppointmentStatus.Confirmed
                };
                await _repository.AddAsync(followUp);
            }

            followUp.FkBranchId = branch.Id;
            followUp.AppointmentDate = date;
            followUp.TimeSlot = slot;
            followUp.DurationMinutes = duration;
            if (followUp.PaymentStatus == (int)PaymentStatus.Unpaid) followUp.FeeAmount = GetFee(branch, VisitType.FollowUp);
            await _repository.SaveChangesAsync();
            return followUp;
        }, BookingLock(branch.Id, date));

    private async Task ApplyDetailsAsync(Core.Entities.Appointment appointment, AppointmentModel dto)
    {
        appointment.PaymentMethod = (int)dto.PaymentMethod;
        await SetPaymentStatusAsync(appointment, dto.PaymentStatus, dto.PaymentAttachment);
        appointment.IsUrgent = dto.IsUrgent;
        appointment.Notes = dto.Notes;
    }

    /// <summary>
    /// Keeps the day the fee was collected, so it counts in the accounts of that day. The transfer file
    /// stays only while the fee is paid electronically, and a new one replaces it.
    /// </summary>
    private async Task SetPaymentStatusAsync(Core.Entities.Appointment appointment, PaymentStatus status, string? attachment)
    {
        // The money goes into the account of a patient
        if (status == PaymentStatus.Paid) EnsurePatientIsKnown(appointment);

        appointment.PaymentStatus = (int)status;
        if (status == PaymentStatus.Unpaid) appointment.FeePaidOn = null;
        else appointment.FeePaidOn ??= ClinicClock.Today;

        var method = (PaymentMethod)appointment.PaymentMethod;
        if (status == PaymentStatus.Unpaid || method == PaymentMethod.Cash) appointment.PaymentAttachment = null;
        else appointment.PaymentAttachment =
            await _attachmentService.GetForPaymentAsync(appointment.FkDoctorId, method, attachment) ?? appointment.PaymentAttachment;
    }

    // ── Rules ──

    private static void ValidateRequest(AppointmentModel model, bool isOnline)
    {
        EnsureDefined(model);
        CleanPatient(model);

        // Otherwise the clinic's own bookings would be counted as online ones
        if (!isOnline && model.BookingSource == BookingSource.Online)
            throw new BusinessValidationException("Choose phone or walk-in as the source.", "BOOKING.INVALID_SOURCE");
    }

    private static void CleanPatient(AppointmentModel model)
    {
        if (string.IsNullOrWhiteSpace(model.PatientName) || model.PatientName.Trim().Length is < 2 or > 200)
            throw new BusinessValidationException("Enter the patient's name.", "BOOKING.NAME_REQUIRED");
        if (!MobileNumber.TryNormalize(model.PatientMobile, out var mobile))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");

        model.PatientName = model.PatientName.Trim();
        model.PatientMobile = mobile;
    }

    private static void EnsurePatientIsKnown(Core.Entities.Appointment appointment)
    {
        if (appointment.FkPatientId == null)
            throw new ConflictException("Say who the patient of this booking is first.", "BOOKING.PATIENT_NOT_CHOSEN");
    }

    private static void EnsureAccepted(PaymentMethod method, PaymentMethodsModel accepted)
    {
        if (method == PaymentMethod.Cash ? !accepted.AcceptCash : !accepted.AcceptElectronic)
            throw new BusinessValidationException("The clinic doesn't take this payment method.", "BOOKING.PAYMENT_NOT_ACCEPTED");
    }

    private static void EnsureDefined(AppointmentModel model)
    {
        if (!Enum.IsDefined(model.VisitType) || !Enum.IsDefined(model.BookingSource)
            || !Enum.IsDefined(model.PaymentMethod) || !Enum.IsDefined(model.PaymentStatus))
            throw new BusinessValidationException("The appointment has an unknown option.");

        if (model.Notes?.Length > MaxNotesLength)
            throw new BusinessValidationException($"Notes can't be longer than {MaxNotesLength} characters.", "BOOKING.NOTES_TOO_LONG");
    }

    private static TimeOnly? ToSlot(TimeSpan? time)
    {
        if (time == null) return null;
        if (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
            throw new BusinessValidationException("Choose a valid time.", "BOOKING.INVALID_TIME");
        return TimeOnly.FromTimeSpan(time.Value);
    }

    /// <summary>The day must be open. A time is optional, but a chosen one must be free.</summary>
    private async Task EnsureCanBookAsync(
        Core.Entities.Branch branch, DateOnly date, TimeOnly? chosenSlot, int duration, bool isOnline, int? exceptId = null)
    {
        if (!branch.IsActive || !await IsWithinWindowAsync(date, branch.FkDoctorId, isOnline))
            throw new BusinessValidationException("This date or time can't be booked.", "BOOKING.DATE_NOT_ALLOWED");

        var workingDay = await GetWorkingDayAsync(branch.Id, date)
            ?? throw new BusinessValidationException("The branch is closed on this day.", "BOOKING.DAY_CLOSED");

        if (chosenSlot is not { } slot)
        {
            // The clinic can still add a late patient, but a patient at home can't join a day that is over
            if (isOnline && IsOver(date, workingDay))
                throw new BusinessValidationException("This date or time can't be booked.", "BOOKING.DATE_NOT_ALLOWED");
            // As many as the times of the day, so that nobody can fill a day without end
            if (isOnline && await _repository.CountOnlineWithoutTimeAsync(branch.Id, date)
                >= TimeSlotGenerator.Generate(workingDay.FromTime, workingDay.ToTime, duration).Count)
                throw new ConflictException("This day is full. Choose a time or another day.", "BOOKING.DAY_FULL");
            return;
        }

        if (IsPast(date, slot))
            throw new BusinessValidationException("This date or time can't be booked.", "BOOKING.DATE_NOT_ALLOWED");

        if (!TimeSlotGenerator.Generate(workingDay.FromTime, workingDay.ToTime, duration).Contains(slot))
            throw new BusinessValidationException(
                "This time is outside the branch's working hours.", "BOOKING.OUTSIDE_HOURS");

        if (IsTaken(slot, duration, await _repository.GetReservedAsync(branch.Id, date, exceptId)))
            throw new ConflictException("This time has just been booked. Choose another one.", "BOOKING.SLOT_TAKEN");
    }

    private async Task<bool> IsWithinWindowAsync(DateOnly date, int doctorId, bool isOnline)
    {
        var days = isOnline
            ? (await _settingService.GetBookingSettingsAsync(doctorId)).BookingWindowDays
            : MaxClinicBookingDays;
        var today = ClinicClock.Today;
        return date >= today && date <= today.AddDays(days);
    }

    private static bool IsPast(DateOnly date, TimeOnly slot) => date.ToDateTime(slot) <= ClinicClock.Now;

    private static bool IsOver(DateOnly date, WorkingDay workingDay) =>
        date.ToDateTime(TimeOnly.MinValue).AddMinutes(TimeSlotGenerator.EndMinute(workingDay.ToTime)) <= ClinicClock.Now;

    private static bool IsTaken(TimeOnly slot, int duration, IEnumerable<Core.Entities.Appointment> reserved) =>
        reserved.Any(a => TimeSlotGenerator.Overlaps(slot, duration, a.TimeSlot!.Value, a.DurationMinutes));

    private static int GetDuration(Core.Entities.Branch branch, VisitType visitType) =>
        visitType == VisitType.Consultation ? branch.ConsultationDuration : branch.FollowupDuration;

    private static decimal GetFee(Core.Entities.Branch branch, VisitType visitType) =>
        visitType == VisitType.Consultation ? branch.ConsultationFee : branch.FollowupFee;

    private static string BookingLock(int branchId, DateOnly date) => $"booking:{branchId}:{date:yyyyMMdd}";

    private async Task<Core.Entities.Branch> GetBranchAsync(int branchId, int doctorId)
    {
        var branch = await _branchRepo.GetByIdAsync(branchId);
        return branch != null && branch.FkDoctorId == doctorId
            ? branch
            : throw new NotFoundException($"Branch {branchId} not found.");
    }

    private Task<WorkingDay?> GetWorkingDayAsync(int branchId, DateOnly date)
    {
        var dayOfWeek = ClinicClock.DayOfWeek(date);
        return _workingDayRepo.FirstOrDefaultAsync(
            wd => wd.FkBranchId == branchId && wd.DayOfWeek == dayOfWeek && wd.IsActive);
    }

    private async Task<Core.Entities.Appointment> GetEntityAsync(int id) =>
        await _repository.GetByIdAsync(id) ?? throw new NotFoundException($"Appointment {id} not found.");
}
