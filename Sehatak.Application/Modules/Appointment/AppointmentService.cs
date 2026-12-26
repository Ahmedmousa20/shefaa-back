using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Patient;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Appointment;

public class AppointmentService : GenericService<Core.Entities.Appointment, AppointmentModel, IGenericRepository<Core.Entities.Appointment>, AppointmentFilterParams>, IAppointmentService
{
    private readonly IGenericRepository<Core.Entities.Branch> _branchRepo;
    private readonly IGenericRepository<WorkingDay> _workingDayRepo;
    private readonly IPatientService _patientService;

    public AppointmentService(
        IGenericRepository<Core.Entities.Appointment> repository,
        IGenericRepository<Core.Entities.Branch> branchRepo,
        IGenericRepository<WorkingDay> workingDayRepo,
        IPatientService patientService,
        IMapper mapper)
        : base(repository, mapper)
    {
        _branchRepo = branchRepo;
        _workingDayRepo = workingDayRepo;
        _patientService = patientService;
    }

    public async Task<Dictionary<string, List<AppointmentModel>>> GetTodayQueueAsync(int doctorId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var appointments = await _repository
            .FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == today)
            .Include(a => a.Patient)
            .Include(a => a.Branch)
            .ToListAsync();

        var mapped = _mapper.Map<List<AppointmentModel>>(appointments);

        // Group into queue columns
        var withDoctor = mapped
            .Where(a => a.Status == AppointmentStatus.WithDoctor)
            .ToList();

        var waiting = mapped
            .Where(a => a.Status == AppointmentStatus.CheckedIn)
            .OrderByDescending(a => a.IsUrgent)
            .ThenBy(a => a.TimeSlot)
            .ToList();

        var expected = mapped
            .Where(a => a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Pending)
            .OrderBy(a => a.TimeSlot)
            .ToList();

        var completed = mapped
            .Where(a => a.Status == AppointmentStatus.Completed
                     || a.Status == AppointmentStatus.Cancelled
                     || a.Status == AppointmentStatus.NoShow)
            .OrderByDescending(a => a.TimeSlot)
            .ToList();

        return new Dictionary<string, List<AppointmentModel>>
        {
            ["withDoctor"] = withDoctor,
            ["waiting"] = waiting,
            ["expected"] = expected,
            ["completed"] = completed
        };
    }

    public async Task<WaitingScreenModel> GetWaitingScreenDataAsync(int doctorId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var appointments = await _repository
            .FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == today)
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .ToListAsync();

        var current = appointments
            .FirstOrDefault(a => a.Status == (int)AppointmentStatus.WithDoctor);

        var waiting = appointments
            .Where(a => a.Status == (int)AppointmentStatus.CheckedIn)
            .OrderByDescending(a => a.IsUrgent)
            .ThenBy(a => a.TimeSlot)
            .ToList();

        var doctor = appointments.FirstOrDefault()?.Doctor;

        return new WaitingScreenModel
        {
            DoctorName = doctor?.DisplayName,
            CurrentPatientName = current?.Patient?.Name,
            NextPatientName = waiting.FirstOrDefault()?.Patient?.Name,
            WaitingCount = waiting.Count
        };
    }

    public async Task<AppointmentModel> TransitionStatusAsync(int appointmentId, AppointmentStatus newStatus)
    {
        var appointment = await _repository.GetByIdAsync(appointmentId)
            ?? throw new NotFoundException($"Appointment {appointmentId} not found.");

        var currentStatus = (AppointmentStatus)appointment.Status;

        // Validate transitions
        var validTransitions = new Dictionary<AppointmentStatus, AppointmentStatus[]>
        {
            [AppointmentStatus.Pending] = [AppointmentStatus.Confirmed, AppointmentStatus.Cancelled],
            [AppointmentStatus.Confirmed] = [AppointmentStatus.CheckedIn, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
            [AppointmentStatus.CheckedIn] = [AppointmentStatus.WithDoctor, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
            [AppointmentStatus.WithDoctor] = [AppointmentStatus.Completed],
        };

        if (!validTransitions.TryGetValue(currentStatus, out var allowed) || !allowed.Contains(newStatus))
        {
            throw new BusinessValidationException(
                $"Cannot transition from {currentStatus} to {newStatus}.");
        }

        appointment.Status = (int)newStatus;
        appointment.LastUpdateDate = DateTime.UtcNow;

        _repository.Update(appointment);
        await _repository.SaveChangesAsync();

        return _mapper.Map<AppointmentModel>(appointment);
    }

    public async Task<List<string>> GetAvailableSlotsAsync(int branchId, DateOnly date)
    {
        var branch = await _branchRepo.GetByIdAsync(branchId)
            ?? throw new NotFoundException($"Branch {branchId} not found.");

        // Map DateOnly DayOfWeek to our custom enum (0=Saturday..6=Friday)
        var dayOfWeek = MapDayOfWeek(date.DayOfWeek);

        var workingDay = await _workingDayRepo
            .FindByCondition(wd => wd.FkBranchId == branchId && wd.DayOfWeek == dayOfWeek && wd.IsActive)
            .FirstOrDefaultAsync();

        if (workingDay == null)
            return []; // Day is off

        // Generate all slots
        var duration = branch.ConsultationDuration;
        var slots = new List<TimeOnly>();
        var current = workingDay.FromTime;

        while (current.AddMinutes(duration) <= workingDay.ToTime)
        {
            slots.Add(current);
            current = current.AddMinutes(duration);
        }

        // Get already booked slots for this date
        var bookedSlots = await _repository
            .FindByCondition(a =>
                a.FkBranchId == branchId
                && a.AppointmentDate == date
                && a.Status != (int)AppointmentStatus.Cancelled
                && a.Status != (int)AppointmentStatus.NoShow)
            .Select(a => a.TimeSlot)
            .ToListAsync();

        // Filter out booked
        var available = slots
            .Where(s => !bookedSlots.Contains(s))
            .Select(s => s.ToString("hh:mm tt", System.Globalization.CultureInfo.InvariantCulture))
            .ToList();

        return available;
    }

    public async Task<AppointmentModel> CreateBookingAsync(AppointmentModel model, int doctorId)
    {
        // Auto-create patient if needed
        var patient = await _patientService.GetOrCreateByMobileAsync(
            model.PatientMobile!, model.PatientName!, doctorId);

        var branch = await _branchRepo.GetByIdAsync(model.FkBranchId)
            ?? throw new NotFoundException($"Branch {model.FkBranchId} not found.");

        // Calculate fee based on visit type
        var fee = model.VisitType == VisitType.Consultation
            ? branch.ConsultationFee
            : branch.FollowupFee;

        var appointment = new Core.Entities.Appointment
        {
            FkPatientId = patient.Id,
            FkBranchId = model.FkBranchId,
            FkDoctorId = doctorId,
            AppointmentDate = DateOnly.FromDateTime(model.AppointmentDate),
            TimeSlot = TimeOnly.FromTimeSpan(model.TimeSlot),
            VisitType = (int)model.VisitType,
            BookingSource = (int)model.BookingSource,
            PaymentMethod = (int)model.PaymentMethod,
            PaymentStatus = (int)model.PaymentStatus,
            Status = (int)AppointmentStatus.Pending,
            IsUrgent = model.IsUrgent,
            Notes = model.Notes,
            FeeAmount = fee,
            CreationDate = DateTime.UtcNow
        };

        await _repository.AddAsync(appointment);
        await _repository.SaveChangesAsync();

        return _mapper.Map<AppointmentModel>(appointment);
    }

    private static int MapDayOfWeek(DayOfWeek day)
    {
        // Map .NET DayOfWeek to our custom enum (0=Saturday..6=Friday)
        return day switch
        {
            DayOfWeek.Saturday => 0,
            DayOfWeek.Sunday => 1,
            DayOfWeek.Monday => 2,
            DayOfWeek.Tuesday => 3,
            DayOfWeek.Wednesday => 4,
            DayOfWeek.Thursday => 5,
            DayOfWeek.Friday => 6,
            _ => 0
        };
    }
}
