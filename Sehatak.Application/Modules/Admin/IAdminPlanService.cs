using Sehatak.Core.Models.Admin;

namespace Sehatak.Application.Modules.Admin;

/// <summary>The subscription plans. The limits are read from the database on every check, so an edit counts at once for every doctor.</summary>
public interface IAdminPlanService
{
    /// <summary>The trial and the hidden plans too.</summary>
    Task<List<AdminPlanModel>> GetAsync();
    Task<AdminPlanModel> AddAsync(AdminPlanModel model);

    /// <summary>A new length counts from the next activation. The end dates that doctors already have don't move.</summary>
    Task<AdminPlanModel> UpdateAsync(AdminPlanModel model);
}
