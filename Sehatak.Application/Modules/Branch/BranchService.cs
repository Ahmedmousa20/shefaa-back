using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Branch;

public class BranchService : GenericService<Core.Entities.Branch, BranchModel, IGenericRepository<Core.Entities.Branch>, BranchFilterParams>, IBranchService
{
    private readonly IGenericRepository<WorkingDay> _workingDayRepo;

    public BranchService(
        IGenericRepository<Core.Entities.Branch> repository,
        IGenericRepository<WorkingDay> workingDayRepo,
        IMapper mapper)
        : base(repository, mapper)
    {
        _workingDayRepo = workingDayRepo;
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
        var branch = _mapper.Map<Core.Entities.Branch>(model);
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

        await _repository.AddAsync(branch);
        await _repository.SaveChangesAsync();

        return _mapper.Map<BranchModel>(branch);
    }

    public async Task<BranchModel> UpdateWithWorkingDaysAsync(BranchModel model)
    {
        var branch = await _repository
            .GetAll()
            .Include(b => b.WorkingDays)
            .FirstOrDefaultAsync(b => b.Id == model.Id)
            ?? throw new NotFoundException($"Branch {model.Id} not found.");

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

        await _repository.SaveChangesAsync();

        return _mapper.Map<BranchModel>(branch);
    }
}
