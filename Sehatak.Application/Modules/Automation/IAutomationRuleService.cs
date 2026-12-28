using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Automation;

public interface IAutomationRuleService
{
    Task<List<AutomationRuleModel>> GetAsync(int doctorId);
    Task<AutomationRuleModel> AddAsync(int doctorId, AutomationRuleModel model);
    Task<AutomationRuleModel> UpdateAsync(int doctorId, AutomationRuleModel model);
    Task<AutomationRuleModel> SetActiveAsync(int doctorId, int id, bool isActive);
    Task DeleteAsync(int doctorId, int id);
    /// <summary>Gives the starting rules to the clinics that never had any.</summary>
    Task AddMissingDefaultsAsync();
}
