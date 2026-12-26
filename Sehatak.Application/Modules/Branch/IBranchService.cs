using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Branch;

public interface IBranchService : IGenericService<Core.Entities.Branch, BranchModel, BranchFilterParams>
{
    Task<IEnumerable<BranchModel>> GetByDoctorIdAsync(int doctorId);
    Task<BranchModel> CreateWithWorkingDaysAsync(BranchModel model, int doctorId);
    Task<BranchModel> UpdateWithWorkingDaysAsync(BranchModel model);
}
