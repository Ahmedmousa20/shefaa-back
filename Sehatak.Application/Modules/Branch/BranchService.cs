using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Common;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Branch;

public class BranchService : GenericService<Core.Entities.Branch, BranchModel, IGenericRepository<Core.Entities.Branch>, BranchFilterParams>, IBranchService
{
    private readonly IGenericRepository<WorkingDay> _workingDayRepo;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IUnitOfWork _unitOfWork;

    public BranchService(
        IGenericRepository<Core.Entities.Branch> repository,
        IGenericRepository<WorkingDay> workingDayRepo,
        ISubscriptionService subscriptionService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _workingDayRepo = workingDayRepo;
        _subscriptionService = subscriptionService;
        _unitOfWork = unitOfWork;
    }

    private static void Validate(BranchModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            throw new BusinessValidationException("Enter the branch name.", "BRANCH.NAME_REQUIRED");
        if (model.ConsultationFee < 0 || model.FollowupFee < 0)
            throw new BusinessValidationException("A fee can't be negative.", "BRANCH.INVALID_FEE");
        if (model.ConsultationDuration is < 5 or > 240 || model.FollowupDuration is < 5 or > 240)
            throw new BusinessValidationException("A visit takes 5 to 240 minutes.", "BRANCH.INVALID_DURATION");

        foreach (var day in model.WorkingDays ?? [])
        {
            var inRange = day.FromTime >= TimeSpan.Zero && day.FromTime < TimeSpan.FromDays(1)
                && day.ToTime >= TimeSpan.Zero && day.ToTime < TimeSpan.FromDays(1);
            if (!Enum.IsDefined(day.DayOfWeek) || !inRange || (day.IsActive
                && TimeSlotGenerator.StartMinute(TimeOnly.FromTimeSpan(day.FromTime))
                    >= TimeSlotGenerator.EndMinute(TimeOnly.FromTimeSpan(day.ToTime))))
                throw new BusinessValidationException("The end of a day must come after its start.", "BRANCH.INVALID_HOURS");
        }
    }

    public async Task<IEnumerable<BranchModel>> GetByDoctorIdAsync(int doctorId)
    {
        var branches = await _repository
            .FindByCondition(b => b.FkDoctorId == doctorId)
            .Include(b => b.WorkingDays)
            .Include(b => b.City)
            .OrderBy(b => b.Id)
            .ToListAsync();

        return _mapper.Map<IEnumerable<BranchModel>>(branches);
    }

    public async Task<BranchModel> CreateWithWorkingDaysAsync(BranchModel model, int doctorId)
    {
        Validate(model);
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
        Validate(model);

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
}
