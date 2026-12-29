using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Common;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Branch;

public class BranchService : GenericService<Core.Entities.Branch, BranchModel, IGenericRepository<Core.Entities.Branch>, BranchFilterParams>, IBranchService
{
    private const int MaxFee = 1_000_000;

    private readonly IGenericRepository<WorkingDay> _workingDayRepo;
    private readonly IGenericRepository<City> _cityRepo;
    private readonly IAppointmentRepository _appointmentRepo;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IUnitOfWork _unitOfWork;

    public BranchService(
        IGenericRepository<Core.Entities.Branch> repository,
        IGenericRepository<WorkingDay> workingDayRepo,
        IGenericRepository<City> cityRepo,
        IAppointmentRepository appointmentRepo,
        ISubscriptionService subscriptionService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _workingDayRepo = workingDayRepo;
        _cityRepo = cityRepo;
        _appointmentRepo = appointmentRepo;
        _subscriptionService = subscriptionService;
        _unitOfWork = unitOfWork;
    }

    private async Task ValidateAsync(BranchModel model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Address = model.Address?.Trim();
        if (model.Name.Length is 0 or > 200)
            throw new BusinessValidationException("Enter the branch name.", "BRANCH.NAME_REQUIRED");
        if (model.Address?.Length > 500)
            throw new BusinessValidationException("The address must be 500 characters or fewer.");
        if (model.ConsultationFee is < 0 or > MaxFee || model.FollowupFee is < 0 or > MaxFee)
            throw new BusinessValidationException($"A fee is between 0 and {MaxFee}.", "BRANCH.INVALID_FEE");
        if (model.ConsultationDuration is < 5 or > 240 || model.FollowupDuration is < 5 or > 240)
            throw new BusinessValidationException("A visit takes 5 to 240 minutes.", "BRANCH.INVALID_DURATION");

        if (model.WorkingDays?.Any(day => day is null) == true)
            throw new BusinessValidationException("A working day is missing.", "BRANCH.INVALID_HOURS");

        foreach (var day in model.WorkingDays ?? [])
        {
            var inRange = day.FromTime >= TimeSpan.Zero && day.FromTime < TimeSpan.FromDays(1)
                && day.ToTime >= TimeSpan.Zero && day.ToTime < TimeSpan.FromDays(1);
            if (!Enum.IsDefined(day.DayOfWeek) || !inRange || (day.IsActive
                && TimeSlotGenerator.StartMinute(TimeOnly.FromTimeSpan(day.FromTime))
                    >= TimeSlotGenerator.EndMinute(TimeOnly.FromTimeSpan(day.ToTime))))
                throw new BusinessValidationException("The end of a day must come after its start.", "BRANCH.INVALID_HOURS");
        }

        if (model.WorkingDays?.DistinctBy(d => d.DayOfWeek).Count() != model.WorkingDays?.Count)
            throw new BusinessValidationException("A day can be listed only once.", "BRANCH.INVALID_HOURS");
        if (model.FkCityId is { } cityId && !await _cityRepo.AnyAsync(c => c.Id == cityId))
            throw new BusinessValidationException("Choose a city from the list.", "BRANCH.INVALID_CITY");
    }

    public async Task<IEnumerable<BranchModel>> GetByDoctorIdAsync(int doctorId)
    {
        var branches = await _repository
            .FindByCondition(b => b.FkDoctorId == doctorId)
            .Include(b => b.WorkingDays)
            .Include(b => b.City)
            .OrderBy(b => b.Id)
            .ToListAsync();

        var today = ClinicClock.Today;
        var bookings = await _appointmentRepo
            .FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == today && a.Status != (int)AppointmentStatus.Cancelled)
            .GroupBy(a => a.FkBranchId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        var models = _mapper.Map<List<BranchModel>>(branches);
        foreach (var model in models) model.TodayBookingsCount = bookings.GetValueOrDefault(model.Id);
        return models;
    }

    public async Task<BranchModel> CreateWithWorkingDaysAsync(BranchModel model, int doctorId)
    {
        await ValidateAsync(model);
        var branch = _mapper.Map<Core.Entities.Branch>(model);
        branch.IsActive = true;
        branch.FkDoctorId = doctorId;

        // Add working days
        if (model.WorkingDays != null)
        {
            branch.WorkingDays = model.WorkingDays.Select(wd => new WorkingDay
            {
                DayOfWeek = (int)wd.DayOfWeek,
                IsActive = wd.IsActive,
                FromTime = TimeOnly.FromTimeSpan(wd.FromTime),
                ToTime = TimeOnly.FromTimeSpan(wd.ToTime)
            }).ToList();
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _subscriptionService.EnsureWithinLimitAsync(doctorId, PlanLimitType.Branches);
            await _repository.AddAsync(branch);
            return await _repository.SaveChangesAsync();
        }, PlanLock.For(doctorId));

        return _mapper.Map<BranchModel>(branch);
    }

    public async Task<BranchModel> UpdateWithWorkingDaysAsync(BranchModel model)
    {
        await ValidateAsync(model);

        var branch = await _repository
            .GetAll()
            .Include(b => b.WorkingDays)
            .FirstOrDefaultAsync(b => b.Id == model.Id)
            ?? throw new NotFoundException($"Branch {model.Id} not found.");

        var isReactivated = !branch.IsActive && model.IsActive;

        // Update branch fields
        _mapper.Map(model, branch);

        // Sync working days (null means "leave them as they are")
        if (model.WorkingDays != null)
        {
            var existingDays = branch.WorkingDays.ToList();

            _workingDayRepo.RemoveRange(existingDays
                .Where(e => model.WorkingDays.All(wd => (int)wd.DayOfWeek != e.DayOfWeek)));

            foreach (var wd in model.WorkingDays)
            {
                var day = existingDays.FirstOrDefault(e => e.DayOfWeek == (int)wd.DayOfWeek);
                if (day == null)
                {
                    day = new WorkingDay { DayOfWeek = (int)wd.DayOfWeek };
                    branch.WorkingDays.Add(day);
                }

                day.IsActive = wd.IsActive;
                day.FromTime = TimeOnly.FromTimeSpan(wd.FromTime);
                day.ToTime = TimeOnly.FromTimeSpan(wd.ToTime);
            }
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (isReactivated)
                await _subscriptionService.EnsureWithinLimitAsync(branch.FkDoctorId, PlanLimitType.Branches);
            return await _repository.SaveChangesAsync();
        }, PlanLock.For(branch.FkDoctorId));

        return _mapper.Map<BranchModel>(branch);
    }

    /// <summary>A branch with appointments is stopped instead, because the patients' history needs it.</summary>
    public override async Task<ApiResponse<bool>> DeleteAsync(int id)
    {
        var branch = await _repository.GetByIdAsync(id) ?? throw new NotFoundException("Branch", id);

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await _appointmentRepo.AnyAsync(a => a.FkBranchId == id))
                throw new ConflictException("The branch has appointments. Stop it instead.", "BRANCH.HAS_BOOKINGS");
            if (!await _repository.AnyAsync(b => b.FkDoctorId == branch.FkDoctorId && b.Id != id))
                throw new BusinessValidationException("The clinic needs at least one branch.", "BRANCH.LAST_ONE");

            _repository.Remove(branch);
            return await _repository.SaveChangesAsync();
        }, PlanLock.For(branch.FkDoctorId));

        return ApiResponse<bool>.Success(true);
    }
}
