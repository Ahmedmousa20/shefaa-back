using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Subscription;

public class SubscriptionService : GenericService<Core.Entities.Subscription, SubscriptionModel, IGenericRepository<Core.Entities.Subscription>, BaseFilterParams>, ISubscriptionService
{
    private readonly IGenericRepository<Core.Entities.Branch> _branchRepo;
    private readonly IGenericRepository<Core.Entities.Assistant> _assistantRepo;
    private readonly IGenericRepository<Core.Entities.WhatsAppMessage> _waMessageRepo;
    private readonly IGenericRepository<Core.Entities.Patient> _patientRepo;

    public SubscriptionService(
        IGenericRepository<Core.Entities.Subscription> repository,
        IGenericRepository<Core.Entities.Branch> branchRepo,
        IGenericRepository<Core.Entities.Assistant> assistantRepo,
        IGenericRepository<Core.Entities.WhatsAppMessage> waMessageRepo,
        IGenericRepository<Core.Entities.Patient> patientRepo,
        IMapper mapper)
        : base(repository, mapper)
    {
        _branchRepo = branchRepo;
        _assistantRepo = assistantRepo;
        _waMessageRepo = waMessageRepo;
        _patientRepo = patientRepo;
    }

    public async Task<SubscriptionModel?> GetCurrentSubscriptionAsync(int doctorId)
    {
        var subscription = await _repository
            .FindByCondition(s => s.FkDoctorId == doctorId
                && (s.Status == (int)SubscriptionStatus.Active
                    || s.Status == (int)SubscriptionStatus.Trial
                    || s.Status == (int)SubscriptionStatus.PendingReview))
            .OrderByDescending(s => s.CreationDate)
            .FirstOrDefaultAsync();

        return subscription == null ? null : _mapper.Map<SubscriptionModel>(subscription);
    }

    public async Task UploadReceiptAsync(int doctorId, string receiptUrl)
    {
        var subscription = await _repository
            .FindByCondition(s => s.FkDoctorId == doctorId)
            .OrderByDescending(s => s.CreationDate)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"No subscription found for doctor {doctorId}.");

        subscription.ReceiptImageUrl = receiptUrl;
        subscription.Status = (int)SubscriptionStatus.PendingReview;
        subscription.LastUpdateDate = DateTime.UtcNow;

        _repository.Update(subscription);
        await _repository.SaveChangesAsync();
    }

    public async Task<bool> CheckPlanLimitAsync(int doctorId, string limitType)
    {
        var subscription = await GetCurrentSubscriptionAsync(doctorId);
        if (subscription == null) return false;

        var plan = (SubscriptionPlan)subscription.Plan;
        var effectivePlan = subscription.Status == (int)SubscriptionStatus.Trial
            ? SubscriptionPlan.Trial
            : plan;

        if (!PlanLimits.Plans.TryGetValue(effectivePlan, out var config))
            return false;

        return limitType.ToLower() switch
        {
            "branches" => await _branchRepo
                .FindByCondition(b => b.FkDoctorId == doctorId && b.IsActive)
                .CountAsync() < config.Branches,

            "assistants" => await _assistantRepo
                .FindByCondition(a => a.FkDoctorId == doctorId && a.IsActive)
                .CountAsync() < config.Assistants,

            "whatsapp" => await GetMonthlyWhatsAppCount(doctorId) < config.WhatsAppMessages,

            "patients" => await _patientRepo
                .FindByCondition(p => p.FkDoctorId == doctorId)
                .CountAsync() < config.Patients,

            _ => true
        };
    }

    public async Task<SubscriptionModel> CreateTrialAsync(int doctorId)
    {
        var trial = new Core.Entities.Subscription
        {
            FkDoctorId = doctorId,
            Plan = (int)SubscriptionPlan.Trial,
            BillingCycle = (int)BillingCycle.Monthly,
            Status = (int)SubscriptionStatus.Trial,
            ActivatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreationDate = DateTime.UtcNow
        };

        await _repository.AddAsync(trial);
        await _repository.SaveChangesAsync();

        return _mapper.Map<SubscriptionModel>(trial);
    }

    public async Task<PlanLimitsUsageModel?> GetPlanLimitsUsageAsync(int doctorId)
    {
        var subscription = await GetCurrentSubscriptionAsync(doctorId);
        if (subscription == null) return null;

        var effectivePlan = subscription.Status == SubscriptionStatus.Trial
            ? SubscriptionPlan.Trial
            : subscription.Plan;
        var config = PlanLimits.GetConfig(effectivePlan);

        static int? Limit(int value) => value == int.MaxValue ? null : value;

        return new PlanLimitsUsageModel
        {
            Plan = effectivePlan,
            Branches = new PlanLimitUsage
            {
                Used = await _branchRepo.FindByCondition(b => b.FkDoctorId == doctorId && b.IsActive).CountAsync(),
                Limit = Limit(config.Branches)
            },
            Assistants = new PlanLimitUsage
            {
                Used = await _assistantRepo.FindByCondition(a => a.FkDoctorId == doctorId && a.IsActive).CountAsync(),
                Limit = Limit(config.Assistants)
            },
            Patients = new PlanLimitUsage
            {
                Used = await _patientRepo.FindByCondition(p => p.FkDoctorId == doctorId).CountAsync(),
                Limit = Limit(config.Patients)
            },
            WhatsAppMessages = new PlanLimitUsage
            {
                Used = await GetMonthlyWhatsAppCount(doctorId),
                Limit = Limit(config.WhatsAppMessages)
            }
        };
    }

    private async Task<int> GetMonthlyWhatsAppCount(int doctorId)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return await _waMessageRepo
            .FindByCondition(m => m.FkDoctorId == doctorId && m.CreationDate >= startOfMonth)
            .CountAsync();
    }
}
