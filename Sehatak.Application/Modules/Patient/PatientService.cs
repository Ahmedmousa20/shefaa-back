using AutoMapper;
using Microsoft.EntityFrameworkCore;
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

public class PatientService : GenericService<Core.Entities.Patient, PatientModel, IGenericRepository<Core.Entities.Patient>, PatientFilterParams>, IPatientService
{
    private readonly IGenericRepository<PatientChronicDisease> _chronicDiseaseRepo;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IUnitOfWork _unitOfWork;

    public PatientService(
        IGenericRepository<Core.Entities.Patient> repository,
        IGenericRepository<PatientChronicDisease> chronicDiseaseRepo,
        ISubscriptionService subscriptionService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _chronicDiseaseRepo = chronicDiseaseRepo;
        _subscriptionService = subscriptionService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApiResponse<PatientModel>> CreateAsync(PatientModel model, int doctorId)
    {
        Normalize(model);

        var created = await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await _repository.AnyAsync(p => p.FkDoctorId == doctorId && p.Mobile == model.Mobile))
                throw new ConflictException("A patient with this mobile number already exists.", "PATIENT.MOBILE_EXISTS");

            var patient = await InsertAsync(model.Name, model.Mobile, (int?)model.Gender, doctorId);
            foreach (var disease in model.ChronicDiseases ?? [])
                await _chronicDiseaseRepo.AddAsync(new PatientChronicDisease { FkPatientId = patient.Id, DiseaseName = disease });
            await _repository.SaveChangesAsync();
            return patient;
        }, PlanLock.For(doctorId));

        return ApiResponse<PatientModel>.Success(_mapper.Map<PatientModel>(created));
    }

    protected override IQueryable<Core.Entities.Patient> ApplyFilters(
        IQueryable<Core.Entities.Patient> query, PatientFilterParams filter)
    {
        query = base.ApplyFilters(query, filter);

        var search = MobileNumber.ToLatinDigits(filter.Search ?? string.Empty).Trim().ToLowerInvariant();
        if (search.Length > 0)
            query = query.Where(p => p.Name.ToLower().Contains(search)
                || p.Mobile.Contains(search)
                || (p.PatientCode != null && p.PatientCode.ToLower().Contains(search)));

        if (filter.HasChronicDisease is { } hasDisease)
            query = query.Where(p => p.ChronicDiseases!.Any() == hasDisease);

        return query;
    }

    protected override void ValidateEntityForUpdate(PatientModel dto) => Normalize(dto);

    private static void Normalize(PatientModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name) || model.Name.Trim().Length > 200)
            throw new BusinessValidationException("Enter the patient's name.", "BOOKING.NAME_REQUIRED");
        if (!MobileNumber.TryNormalize(model.Mobile, out var mobile))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");
        if (model.Gender != null && !Enum.IsDefined(model.Gender.Value))
            throw new BusinessValidationException("Unknown gender.");

        model.Name = model.Name.Trim();
        model.Mobile = mobile;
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

    public async Task<PatientModel> GetOrCreateByMobileAsync(string mobile, string name, int doctorId)
    {
        var patient = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            await _repository.FirstOrDefaultAsync(p => p.FkDoctorId == doctorId && p.Mobile == mobile)
            ?? await InsertAsync(name, mobile, null, doctorId), PlanLock.For(doctorId));

        return _mapper.Map<PatientModel>(patient);
    }

    public async Task UpdateChronicDiseasesAsync(int patientId, List<string> diseases)
    {
        var patient = await _repository.GetByIdAsync(patientId)
            ?? throw new NotFoundException($"Patient {patientId} not found.");

        // Remove existing
        var existing = await _chronicDiseaseRepo
            .FindByCondition(cd => cd.FkPatientId == patientId)
            .ToListAsync();
        _chronicDiseaseRepo.RemoveRange(existing);

        // Add new
        foreach (var disease in diseases)
        {
            await _chronicDiseaseRepo.AddAsync(new PatientChronicDisease
            {
                FkPatientId = patientId,
                DiseaseName = disease
            });
        }

        await _chronicDiseaseRepo.SaveChangesAsync();
    }

    public async Task<IEnumerable<PatientModel>> GetByDoctorIdAsync(int doctorId)
    {
        var patients = await _repository
            .FindByCondition(p => p.FkDoctorId == doctorId)
            .Include(p => p.ChronicDiseases)
            .OrderByDescending(p => p.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PatientModel>>(patients);
    }
}
