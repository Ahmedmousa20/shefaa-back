using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IAutomationRuleRepository : IGenericRepository<AutomationRule>
{
    Task<List<AutomationRule>> GetByDoctorAsync(int doctorId);
    Task<Dictionary<int, int>> GetSentCountsAsync(int doctorId);
    /// <summary>Rules of all clinics that are on and have an approved text.</summary>
    Task<List<AutomationRule>> GetSendableAsync();
    /// <summary>Active doctors that don't have this setting yet.</summary>
    Task<List<int>> GetDoctorsWithoutSettingAsync(string settingKey);

    Task<WhatsAppTemplate?> GetTemplateAsync(string name);
    void AddTemplate(WhatsAppTemplate template);
    /// <summary>Texts in use that Meta doesn't have yet, or whose answer was last asked for before the given time.</summary>
    Task<List<WhatsAppTemplate>> GetTemplatesToCheckAsync(DateTime checkedBefore, int count);
    /// <summary>The rules that wait for this text send it from now on.</summary>
    Task UseApprovedTemplateAsync(int templateId);
    /// <summary>Asks Meta about the text again, after it refused to send it.</summary>
    Task RecheckTemplateAsync(int templateId);
}
