using AutoMapper;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Patient;

public class PatientService : GenericService<Core.Entities.Patient, PatientModel, IPatientRepository, PatientFilterParams>, IPatientService
{
    private const int MaxDiseases = 20;
    private const int MaxDiseaseLength = 100;

    private readonly ISubscriptionService _subscriptionService;
    private readonly IUnitOfWork _unitOfWork;

    public PatientService(
        IPatientRepository repository,
        ISubscriptionService subscriptionService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _subscriptionService = subscriptionService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApiResponse<PatientModel>> CreateAsync(PatientModel model, int doctorId)
    {
        Normalize(model);

        var created = await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await _repository.AnyAsync(p => p.FkDoctorId == doctorId && p.Mobile == model.Mobile))
                throw MobileExists();

            var patient = await InsertAsync(model.Name, model.Mobile, (int?)model.Gender, doctorId);
            SetDiseases(patient, model.ChronicDiseases ?? []);
            patient.WhatsappOptIn = model.WhatsappOptIn ?? false;
            patient.BirthDate = model.BirthDate;
            await _repository.SaveChangesAsync();
            return patient;
        }, PlanLock.For(doctorId));

        return ApiResponse<PatientModel>.Success(_mapper.Map<PatientModel>(created));
    }

    public override async Task<ApiResponse<PatientModel>> UpdateAsync(PatientModel dto)
    {
        Normalize(dto);

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var patient = await _repository.GetForUpdateAsync(dto.Id)
                ?? throw new NotFoundException("Patient", dto.Id);
            // A family that already shares a number can be edited without changing it
            if (patient.Mobile != dto.Mobile
                && await _repository.AnyAsync(p => p.FkDoctorId == patient.FkDoctorId && p.Mobile == dto.Mobile))
                throw MobileExists();

            _mapper.Map(dto, patient);
            patient.WhatsappOptIn = dto.WhatsappOptIn ?? patient.WhatsappOptIn;
            // Null leaves the list as it is; an empty list clears it
            if (dto.ChronicDiseases != null) SetDiseases(patient, dto.ChronicDiseases);
            return await _repository.SaveChangesAsync();
        }, PlanLock.For(dto.FkDoctorId));

        return ApiResponse<PatientModel>.Success((await GetByIdAsync(dto.Id))!);
    }

    public override async Task<PatientModel?> GetByIdAsync(int id) =>
        ToModel(await _repository.GetWithStatsAsync(id) ?? throw new NotFoundException("Patient", id));

    public override async Task<PaginatedResult<PatientModel>> GetAllWithPagingAsync(
        PagingAndSortingParams pagingParams, PatientFilterParams? filter = null)
    {
        var pageNumber = Math.Max(pagingParams.PageNumber, 1);
        var pageSize = Math.Clamp(pagingParams.PageSize, 1, 200);
        var (items, total) = await _repository.SearchAsync(filter ?? new PatientFilterParams(), pageNumber, pageSize);

        return new PaginatedResult<PatientModel>
        {
            List = items.Select(ToModel).ToList(),
            PaginationInfo = new PagingInfo
            {
                CurrentPage = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize),
                TotalItems = total
            }
        };
    }

    private PatientModel ToModel(PatientWithStats row)
    {
        var model = _mapper.Map<PatientModel>(row.Patient);
        model.VisitsCount = row.VisitsCount;
        model.LastBookingDate = row.LastBookingDate;
        return model;
    }

    private static ConflictException MobileExists() =>
        new("A patient with this mobile number already exists.", "PATIENT.MOBILE_EXISTS");

    private static void SetDiseases(Core.Entities.Patient patient, List<string> diseases)
    {
        foreach (var removed in patient.ChronicDiseases.Where(d => !diseases.Contains(d.DiseaseName)).ToList())
            patient.ChronicDiseases.Remove(removed);
        foreach (var added in diseases.Except(patient.ChronicDiseases.Select(d => d.DiseaseName)).ToList())
            patient.ChronicDiseases.Add(new PatientChronicDisease { DiseaseName = added });
    }

    private static void Normalize(PatientModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name) || model.Name.Trim().Length is < 2 or > 200)
            throw new BusinessValidationException("Enter the patient's name.", "BOOKING.NAME_REQUIRED");
        if (!MobileNumber.TryNormalize(model.Mobile, out var mobile))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");
        if (model.Gender != null && !Enum.IsDefined(model.Gender.Value))
            throw new BusinessValidationException("Unknown gender.");
        if (model.BirthDate is { } birthDate && (birthDate > ClinicClock.Today || birthDate.Year < 1900))
            throw new BusinessValidationException("Enter a valid birth date.", "PATIENT.INVALID_BIRTH_DATE");

        model.Name = model.Name.Trim();
        model.Mobile = mobile;
        model.ChronicDiseases = model.ChronicDiseases?.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).Distinct().ToList();
        if (model.ChronicDiseases is { } diseases && (diseases.Count > MaxDiseases || diseases.Any(d => d.Length > MaxDiseaseLength)))
            throw new BusinessValidationException(
                $"Up to {MaxDiseases} diseases of {MaxDiseaseLength} characters each.", "PATIENT.DISEASES_TOO_LONG");
    }

    /// <summary>Checks the plan, then adds the patient. Call it inside a transaction that holds PlanLock.</summary>
    private async Task<Core.Entities.Patient> InsertAsync(string name, string mobile, int? gender, int doctorId)
    {
        await _subscriptionService.EnsureWithinLimitAsync(doctorId, PlanLimitType.Patients);

        var patient = new Core.Entities.Patient { FkDoctorId = doctorId, Name = name, Mobile = mobile, Gender = gender };
        await _repository.AddAsync(patient);
        await _repository.SaveChangesAsync();

        // The code comes from the id, which exists only after the first save
        patient.PatientCode = "P" + patient.Id.ToString("D4");
        await _repository.SaveChangesAsync();
        return patient;
    }

    public async Task<List<PatientModel>> GetByMobileAsync(string mobile, int doctorId)
    {
        if (!MobileNumber.TryNormalize(mobile, out var normalized))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");

        return _mapper.Map<List<PatientModel>>(await FindByMobileAsync(normalized, doctorId));
    }

    public async Task<PatientModel?> GetOrCreateForBookingAsync(AppointmentModel booking, int doctorId, bool isOnline)
    {
        var patient = await _unitOfWork.ExecuteInTransactionAsync<Core.Entities.Patient?>(async () =>
        {
            // The clinic is asked later. A visitor of the public page can't be, because that would tell them who has this number.
            if (isOnline && await IsOfAnotherPatientAsync(booking, doctorId)) return null;

            var found = await FindForBookingAsync(booking, doctorId)
                ?? await InsertAsync(booking.PatientName!, booking.PatientMobile!, null, doctorId);
            // A booking can give the consent but not take it back: that is done in the patient's file
            if (booking.WhatsappOptIn && !found.WhatsappOptIn)
            {
                found = (await _repository.GetByIdAsync(found.Id))!;
                found.WhatsappOptIn = true;
                await _repository.SaveChangesAsync();
            }
            return found;
        }, PlanLock.For(doctorId));

        return patient == null ? null : _mapper.Map<PatientModel>(patient);
    }

    private async Task<bool> IsOfAnotherPatientAsync(AppointmentModel booking, int doctorId)
    {
        var sameMobile = await FindByMobileAsync(booking.PatientMobile!, doctorId);
        return sameMobile.Count > 0 && !sameMobile.Any(p => PersonName.IsSame(p.Name, booking.PatientName));
    }

    /// <summary>Null when the booking is for a patient who isn't registered yet.</summary>
    private async Task<Core.Entities.Patient?> FindForBookingAsync(AppointmentModel booking, int doctorId)
    {
        if (booking.FkPatientId > 0)
            return await _repository.FirstOrDefaultAsync(p => p.Id == booking.FkPatientId && p.FkDoctorId == doctorId)
                ?? throw new NotFoundException("Patient", booking.FkPatientId);

        var sameMobile = await FindByMobileAsync(booking.PatientMobile!, doctorId);
        if (sameMobile.Count == 0) return null;

        var sameName = sameMobile.FirstOrDefault(p => PersonName.IsSame(p.Name, booking.PatientName));
        if (sameName != null) return sameName;

        if (booking.IsNewPatient) return null;

        throw new ConflictException(
            "This mobile number belongs to a patient with another name.", "BOOKING.MOBILE_OF_ANOTHER_PATIENT");
    }

    private async Task<List<Core.Entities.Patient>> FindByMobileAsync(string mobile, int doctorId)
    {
        var patients = await _repository.ListAsync(p => p.FkDoctorId == doctorId && p.Mobile == mobile);
        return patients.OrderBy(p => p.Id).ToList();
    }
}
