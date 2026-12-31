using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Modules.Automation;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models.Admin;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Admin;

public class AdminPlanService(
    IGenericRepository<SubscriptionPlanEntity> planRepo,
    IGenericRepository<Core.Entities.Subscription> subscriptionRepo,
    IUnitOfWork unitOfWork,
    IMapper mapper) : IAdminPlanService
{
    private const int MaxNameLength = 100;
    private const int MaxNumber = 1_000_000;
    private const int MaxYears = 10;

    // Two plans that are added together must not get the same id
    private const string Lock = "subscription-plans";

    public async Task<List<AdminPlanModel>> GetAsync()
    {
        var counts = await subscriptionRepo
            .FindByCondition(s => s.Status != (int)SubscriptionStatus.Cancelled)
            .GroupBy(s => s.Plan)
            .ToDictionaryAsync(g => g.Key, g => g.Select(s => s.FkDoctorId).Distinct().Count());

        var plans = await planRepo.GetAll().AsNoTracking()
            .OrderBy(p => p.Id != (int)SubscriptionPlan.Trial).ThenBy(p => p.Price).ThenBy(p => p.SortOrder)
            .ToListAsync();

        var models = mapper.Map<List<AdminPlanModel>>(plans);
        foreach (var model in models) model.DoctorsCount = counts.GetValueOrDefault(model.Id);
        return models;
    }

    public async Task<AdminPlanModel> AddAsync(AdminPlanModel model)
    {
        var plan = new SubscriptionPlanEntity();
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            plan.Id = await planRepo.GetAll().MaxAsync(p => p.Id) + 1;
            plan.SortOrder = plan.Id;
            Fill(plan, model);
            await planRepo.AddAsync(plan);
            return await planRepo.SaveChangesAsync();
        }, Lock);
        return await GetModelAsync(plan.Id);
    }

    public async Task<AdminPlanModel> UpdateAsync(AdminPlanModel model)
    {
        var plan = await planRepo.GetByIdAsync(model.Id) ?? throw new NotFoundException("Subscription plan", model.Id);
        Fill(plan, model);
        await planRepo.SaveChangesAsync();
        return await GetModelAsync(plan.Id);
    }

    private async Task<AdminPlanModel> GetModelAsync(int id) => (await GetAsync()).Single(p => p.Id == id);

    private static void Fill(SubscriptionPlanEntity plan, AdminPlanModel model)
    {
        FillNames(plan, model);
        FillLimits(plan, model);
        if (plan.Id == (int)SubscriptionPlan.Trial) FillTrialDays(plan, model);
        else FillPriceAndDuration(plan, model);
    }

    private static void FillNames(SubscriptionPlanEntity plan, AdminPlanModel model)
    {
        plan.Name = model.Name?.Trim() ?? string.Empty;
        plan.NameAr = model.NameAr?.Trim() ?? string.Empty;
        if (plan.Name.Length is 0 or > MaxNameLength || plan.NameAr.Length is 0 or > MaxNameLength)
            throw new BusinessValidationException($"Write a name of up to {MaxNameLength} characters in both languages.", "PLAN.NAME_REQUIRED");
    }

    private static void FillLimits(SubscriptionPlanEntity plan, AdminPlanModel model)
    {
        // Sign-up gives every clinic its first branch
        EnsureLimit(model.BranchesLimit, min: 1);
        EnsureLimit(model.AssistantsLimit);
        EnsureLimit(model.PatientsLimit, min: 1);
        EnsureLimit(model.WhatsAppMessagesLimit);
        EnsureLimit(model.AutomationsLimit, max: AutomationRuleService.MaxRules);

        plan.BranchesLimit = model.BranchesLimit;
        plan.AssistantsLimit = model.AssistantsLimit;
        plan.PatientsLimit = model.PatientsLimit;
        plan.WhatsAppMessagesLimit = model.WhatsAppMessagesLimit;
        plan.AutomationsLimit = model.AutomationsLimit;
    }

    /// <summary>The trial is free, its length is in days, and every new doctor starts with it, so it can't be hidden.</summary>
    private static void FillTrialDays(SubscriptionPlanEntity plan, AdminPlanModel model)
    {
        if (model.TrialDays is null or < 1 or > 365)
            throw new BusinessValidationException("The trial takes 1 to 365 days.", "PLAN.INVALID_DURATION");

        plan.TrialDays = model.TrialDays;
    }

    private static void FillPriceAndDuration(SubscriptionPlanEntity plan, AdminPlanModel model)
    {
        var price = Math.Round(model.Price, 2);
        if (price is <= 0 or > MaxNumber)
            throw new BusinessValidationException($"The price is more than 0 and up to {MaxNumber}.", "PLAN.INVALID_PRICE");
        if (model.DurationValue == null || model.DurationValue < 1 || model.DurationValue > MaxDuration(model.DurationUnit))
            throw new BusinessValidationException($"Choose a length of up to {MaxYears} years.", "PLAN.INVALID_DURATION");

        plan.Price = price;
        plan.DurationValue = model.DurationValue;
        plan.DurationUnit = (int?)model.DurationUnit;
        plan.IsActive = model.IsActive;
    }

    private static int MaxDuration(PlanDurationUnit? unit) => unit switch
    {
        PlanDurationUnit.Week => MaxYears * 52,
        PlanDurationUnit.Month => MaxYears * 12,
        PlanDurationUnit.Year => MaxYears,
        _ => 0
    };

    /// <summary>A null limit means unlimited.</summary>
    private static void EnsureLimit(int? limit, int min = 0, int max = MaxNumber)
    {
        if (limit < min || limit > max)
            throw new BusinessValidationException($"A limit is between {min} and {max}.", "PLAN.INVALID_LIMIT");
    }
}
