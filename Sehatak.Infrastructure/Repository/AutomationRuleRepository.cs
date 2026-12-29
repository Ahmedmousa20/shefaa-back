using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class AutomationRuleRepository(ApplicationDbContext context)
    : GenericRepository<AutomationRule>(context), IAutomationRuleRepository
{
    private readonly ApplicationDbContext _context = context;

    public Task<List<AutomationRule>> GetByDoctorAsync(int doctorId) =>
        FindByCondition(r => r.FkDoctorId == doctorId).Include(r => r.Template).Include(r => r.LiveTemplate).OrderBy(r => r.Id).ToListAsync();

    public Task<Dictionary<int, int>> GetSentCountsAsync(int doctorId) =>
        _context.WhatsAppMessages
            .Where(m => m.FkDoctorId == doctorId && m.FkAutomationRuleId != null && m.SentAt != null)
            .GroupBy(m => m.FkAutomationRuleId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

    public Task<List<AutomationRule>> GetSendableAsync(List<int> doctorIds) =>
        FindByCondition(r => doctorIds.Contains(r.FkDoctorId) && r.ActiveSince != null && r.LiveTemplate!.Status == (int)WhatsAppTemplateStatus.Approved)
            .Include(r => r.LiveTemplate)
            .OrderBy(r => r.Id)
            .ToListAsync();

    public Task<List<int>> GetDoctorsWithoutSettingAsync(string settingKey) =>
        _context.Doctors
            .Where(d => d.IsActive && !_context.DoctorSettings.Any(s => s.FkDoctorId == d.Id && s.SettingKey == settingKey))
            .Select(d => d.Id)
            .ToListAsync();

    public Task<WhatsAppTemplate?> GetTemplateAsync(int doctorId, string name) =>
        _context.WhatsAppTemplates.FirstOrDefaultAsync(t => t.FkDoctorId == doctorId && t.Name == name);

    public void AddTemplate(WhatsAppTemplate template) => _context.WhatsAppTemplates.Add(template);

    public Task<List<WhatsAppTemplate>> GetTemplatesToCheckAsync(List<int> doctorIds, DateTime checkedBefore, int count) =>
        _context.WhatsAppTemplates
            .Where(t => doctorIds.Contains(t.FkDoctorId))
            .Where(t => t.Status == (int)WhatsAppTemplateStatus.NotSubmitted
                || (t.Status == (int)WhatsAppTemplateStatus.Pending && (t.LastCheckedAt == null || t.LastCheckedAt < checkedBefore)))
            .Where(t => _context.AutomationRules.Any(r => r.FkTemplateId == t.Id || r.FkLiveTemplateId == t.Id))
            .OrderBy(t => t.LastCheckedAt ?? t.CreationDate)
            .Take(count)
            .ToListAsync();

    public Task UseApprovedTemplateAsync(int templateId) =>
        _context.AutomationRules
            .Where(r => r.FkTemplateId == templateId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.FkLiveTemplateId, templateId).SetProperty(r => r.LiveBody, r => r.Body));

    public Task RecheckTemplateAsync(int templateId) =>
        _context.WhatsAppTemplates
            .Where(t => t.Id == templateId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.Status, (int)WhatsAppTemplateStatus.Pending)
                .SetProperty(t => t.LastCheckedAt, (DateTime?)null));

    public async Task ResetTemplatesAsync(int doctorId)
    {
        await _context.AutomationRules
            .Where(r => r.FkDoctorId == doctorId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.FkLiveTemplateId, (int?)null).SetProperty(r => r.LiveBody, (string?)null));
        await _context.WhatsAppTemplates
            .Where(t => t.FkDoctorId == doctorId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.Status, (int)WhatsAppTemplateStatus.NotSubmitted)
                .SetProperty(t => t.RejectionReason, (string?)null)
                .SetProperty(t => t.LastCheckedAt, (DateTime?)null));
    }
}
