using Sehatak.Application.Constants;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Automation;

public class AutomationRuleService(
    IAutomationRuleRepository repository,
    IGenericRepository<DoctorSetting> settings,
    ISubscriptionService subscriptions,
    IUnitOfWork unitOfWork) : IAutomationRuleService
{
    // On and off together. The plan limits the rules that are on.
    public const int MaxRules = 100;
    private const int MinMinutesBefore = 15;
    public const int MaxDaysBefore = 30;

    // Rules with the same text share its row, so it is never added twice
    private const string Lock = "automation-rules";

    public async Task<List<AutomationRuleModel>> GetAsync(int doctorId)
    {
        foreach (var set in AutomationDefaults.Sets) await AddDefaultsAsync(doctorId, set);
        var counts = await repository.GetSentCountsAsync(doctorId);
        return (await repository.GetByDoctorAsync(doctorId)).Select(r => ToModel(r, counts.GetValueOrDefault(r.Id))).ToList();
    }

    public async Task<AutomationRuleModel> AddAsync(int doctorId, AutomationRuleModel model)
    {
        var rule = new AutomationRule { FkDoctorId = doctorId, ActiveSince = model.IsActive ? DateTime.UtcNow : null };
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await repository.CountAsync(r => r.FkDoctorId == doctorId) >= MaxRules)
                throw new BusinessValidationException($"A clinic can have {MaxRules} rules at most.", "AUTOMATION.TOO_MANY");
            if (model.IsActive) await subscriptions.EnsureWithinLimitAsync(doctorId, PlanLimitType.Automations);
            await FillAsync(rule, model);
            await repository.AddAsync(rule);
            return await repository.SaveChangesAsync();
        }, Lock);
        return await GetModelAsync(doctorId, rule.Id);
    }

    public async Task<AutomationRuleModel> UpdateAsync(int doctorId, AutomationRuleModel model)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var rule = await GetEntityAsync(doctorId, model.Id);
            // Bookings from before a new event or type was chosen get no message, as with a new rule
            if (rule.ActiveSince != null && (rule.Trigger != (int)model.Trigger || rule.VisitType != (int)model.VisitType)) rule.ActiveSince = DateTime.UtcNow;
            await SetActiveAsync(rule, model.IsActive);
            await FillAsync(rule, model);
            return await repository.SaveChangesAsync();
        }, Lock);
        return await GetModelAsync(doctorId, model.Id);
    }

    public async Task<AutomationRuleModel> SetActiveAsync(int doctorId, int id, bool isActive)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await SetActiveAsync(await GetEntityAsync(doctorId, id), isActive);
            return await repository.SaveChangesAsync();
        }, Lock);
        return await GetModelAsync(doctorId, id);
    }

    public async Task DeleteAsync(int doctorId, int id)
    {
        repository.Remove(await GetEntityAsync(doctorId, id));
        await repository.SaveChangesAsync();
    }

    public async Task AddMissingDefaultsAsync()
    {
        foreach (var set in AutomationDefaults.Sets)
            foreach (var doctorId in await repository.GetDoctorsWithoutSettingAsync(set.SettingKey))
                await AddDefaultsAsync(doctorId, set);
    }

    private async Task AddDefaultsAsync(int doctorId, AutomationDefaults.Set set)
    {
        if (await HasDefaultsAsync(doctorId, set)) return;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await HasDefaultsAsync(doctorId, set)) return 0;

            var usage = (await subscriptions.GetPlanLimitsUsageAsync(doctorId))?.Automations;
            var limit = usage?.Limit ?? int.MaxValue;
            var used = usage?.Used ?? 0;
            foreach (var item in set.Rules)
            {
                // On from the start, so the first booking of a new clinic isn't missed. What the plan has no room for is added off.
                var rule = new AutomationRule { FkDoctorId = doctorId, ActiveSince = used < limit ? DateTime.UnixEpoch : null };
                used++;
                await FillAsync(rule, new AutomationRuleModel
                {
                    Name = item.Name, VisitType = set.VisitType, Trigger = item.Trigger, Body = item.Body,
                    OffsetValue = item.OffsetValue, OffsetUnit = item.OffsetUnit
                });
                await repository.AddAsync(rule);
                await repository.SaveChangesAsync();
            }
            await settings.AddAsync(new DoctorSetting { FkDoctorId = doctorId, SettingKey = set.SettingKey, SettingValue = bool.TrueString });
            return await settings.SaveChangesAsync();
        }, Lock);
    }

    private Task<bool> HasDefaultsAsync(int doctorId, AutomationDefaults.Set set) =>
        settings.AnyAsync(s => s.FkDoctorId == doctorId && s.SettingKey == set.SettingKey);

    private async Task<AutomationRule> GetEntityAsync(int doctorId, int id)
    {
        var rule = await repository.GetByIdAsync(id);
        return rule?.FkDoctorId == doctorId ? rule : throw new NotFoundException(nameof(AutomationRule), id);
    }

    private async Task<AutomationRuleModel> GetModelAsync(int doctorId, int id) => (await GetAsync(doctorId)).Single(r => r.Id == id);

    /// <summary>A rule that is already on stays on, even above a limit that was lowered.</summary>
    private async Task SetActiveAsync(AutomationRule rule, bool isActive)
    {
        if (!isActive)
        {
            rule.ActiveSince = null;
            return;
        }
        if (rule.ActiveSince != null) return;

        await subscriptions.EnsureWithinLimitAsync(rule.FkDoctorId, PlanLimitType.Automations);
        rule.ActiveSince = DateTime.UtcNow;
    }

    private async Task FillAsync(AutomationRule rule, AutomationRuleModel model)
    {
        rule.Name = model.Name.Trim();
        if (rule.Name.Length == 0)
            throw new BusinessValidationException("Write a name for the rule.", "AUTOMATION.NAME_REQUIRED");

        rule.VisitType = (int)model.VisitType;
        rule.Trigger = (int)model.Trigger;
        rule.OffsetValue = null;
        rule.OffsetUnit = null;
        if (model.Trigger == AutomationTrigger.BeforeAppointment)
        {
            rule.OffsetValue = model.OffsetValue;
            rule.OffsetUnit = (int?)model.OffsetUnit;
            if (model.OffsetValue is not (> 0 and <= 60 * 24 * MaxDaysBefore) || model.OffsetUnit == null
                || TimeBefore(rule) < TimeSpan.FromMinutes(MinMinutesBefore) || TimeBefore(rule) > TimeSpan.FromDays(MaxDaysBefore))
                throw new BusinessValidationException(
                    $"Choose a time from {MinMinutesBefore} minutes to {MaxDaysBefore} days before.", "AUTOMATION.INVALID_TIME");
        }

        rule.Body = AutomationText.Normalize(model.Body);
        var (name, body, examples) = AutomationText.ToTemplate(rule.Body);
        var template = await repository.GetTemplateAsync(rule.FkDoctorId, name);
        if (template == null)
        {
            template = new WhatsAppTemplate { FkDoctorId = rule.FkDoctorId, Name = name, Body = body, Examples = examples };
            repository.AddTemplate(template);
            await repository.SaveChangesAsync();
        }

        rule.FkTemplateId = template.Id;
        if (template.Status == (int)WhatsAppTemplateStatus.Approved)
        {
            rule.FkLiveTemplateId = template.Id;
            rule.LiveBody = rule.Body;
        }
    }

    public static TimeSpan TimeBefore(AutomationRule rule) => (AutomationOffsetUnit?)rule.OffsetUnit switch
    {
        AutomationOffsetUnit.Minute => TimeSpan.FromMinutes(rule.OffsetValue ?? 0),
        AutomationOffsetUnit.Hour => TimeSpan.FromHours(rule.OffsetValue ?? 0),
        AutomationOffsetUnit.Day => TimeSpan.FromDays(rule.OffsetValue ?? 0),
        _ => TimeSpan.Zero
    };

    private static AutomationRuleModel ToModel(AutomationRule rule, int sentCount) => new()
    {
        Id = rule.Id,
        Name = rule.Name,
        VisitType = (VisitType)rule.VisitType,
        Trigger = (AutomationTrigger)rule.Trigger,
        OffsetValue = rule.OffsetValue,
        OffsetUnit = (AutomationOffsetUnit?)rule.OffsetUnit,
        Body = rule.Body,
        IsActive = rule.ActiveSince != null,
        SentCount = sentCount,
        TextStatus = (WhatsAppTemplateStatus)rule.Template!.Status,
        RejectionReason = rule.Template.RejectionReason,
        LiveBody = rule.FkLiveTemplateId != rule.FkTemplateId && rule.LiveTemplate?.Status == (int)WhatsAppTemplateStatus.Approved ? rule.LiveBody : null
    };
}
