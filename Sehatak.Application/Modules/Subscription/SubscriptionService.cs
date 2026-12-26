using AutoMapper;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Core.Common;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Subscription;

public class SubscriptionService : GenericService<Core.Entities.Subscription, SubscriptionModel, IGenericRepository<Core.Entities.Subscription>, BaseFilterParams>, ISubscriptionService
{
    private const int TrialDays = 7;

    private readonly IGenericRepository<Core.Entities.Branch> _branchRepo;
    private readonly IGenericRepository<Core.Entities.Assistant> _assistantRepo;
    private readonly IGenericRepository<Core.Entities.WhatsAppMessage> _waMessageRepo;
    private readonly IGenericRepository<Core.Entities.Patient> _patientRepo;
    private readonly IGenericRepository<SubscriptionPlanEntity> _planRepo;

    public SubscriptionService(
        IGenericRepository<Core.Entities.Subscription> repository,
        IGenericRepository<Core.Entities.Branch> branchRepo,
        IGenericRepository<Core.Entities.Assistant> assistantRepo,
        IGenericRepository<Core.Entities.WhatsAppMessage> waMessageRepo,
        IGenericRepository<Core.Entities.Patient> patientRepo,
        IGenericRepository<SubscriptionPlanEntity> planRepo,
        IMapper mapper)
        : base(repository, mapper)
    {
        _branchRepo = branchRepo;
        _assistantRepo = assistantRepo;
        _waMessageRepo = waMessageRepo;
        _patientRepo = patientRepo;
        _planRepo = planRepo;
    }

    public async Task<SubscriptionModel?> GetCurrentSubscriptionAsync(int doctorId)
    {
        var subscription = await GetLatestAsync(doctorId);
        return subscription == null ? null : _mapper.Map<SubscriptionModel>(subscription);
    }

    public async Task<IEnumerable<SubscriptionPlanModel>> GetPlansAsync()
    {
        var plans = await _planRepo.ListAsync(p => p.IsActive && p.Id != (int)SubscriptionPlan.Trial);
        return _mapper.Map<IEnumerable<SubscriptionPlanModel>>(plans.OrderBy(p => p.SortOrder));
    }

    public async Task SubmitPaymentAsync(int doctorId, PaymentRequestModel request, string receiptPath)
    {
        var plan = (int)request.Plan!.Value;
        if (request.Plan == SubscriptionPlan.Trial || !Enum.IsDefined(request.BillingCycle!.Value)
            || !await _planRepo.AnyAsync(p => p.Id == plan && p.IsActive))
            throw new BusinessValidationException("Choose a paid plan and a billing cycle.", "PLAN.INVALID_CHOICE");

        var subscription = await GetLatestAsync(doctorId)
            ?? throw new NotFoundException($"No subscription found for doctor {doctorId}.");

        subscription.ReceiptImageUrl = receiptPath;
        subscription.RequestedPlan = plan;
        subscription.RequestedBillingCycle = (int)request.BillingCycle.Value;
        subscription.PaymentMethod = request.PaymentMethod;
        subscription.Status = (int)SubscriptionStatus.PendingReview;

        _repository.Update(subscription);
        await _repository.SaveChangesAsync();
    }

    public async Task EnsureActiveAsync(int doctorId)
    {
        if (IsExpired(await GetLatestAsync(doctorId)))
            throw new PlanLimitExceededException();
    }

    public async Task EnsureWithinLimitAsync(int doctorId, PlanLimitType limitType)
    {
        var subscription = await GetLatestAsync(doctorId);
        if (IsExpired(subscription))
            throw new PlanLimitExceededException();

        var limit = GetLimit(await GetPlanAsync(subscription!.Plan), limitType);
        if (limit != null && await CountUsedAsync(doctorId, limitType) >= limit)
            throw new PlanLimitExceededException(limitType.ToString(), limit.Value);
    }

    public async Task<SubscriptionModel> CreateTrialAsync(int doctorId)
    {
        var now = DateTime.UtcNow;
        var trial = new Core.Entities.Subscription
        {
            FkDoctorId = doctorId,
            Plan = (int)SubscriptionPlan.Trial,
            BillingCycle = (int)BillingCycle.Monthly,
            Status = (int)SubscriptionStatus.Trial,
            ActivatedAt = now,
            ExpiresAt = now.AddDays(TrialDays)
        };

        await _repository.AddAsync(trial);
        await _repository.SaveChangesAsync();

        return _mapper.Map<SubscriptionModel>(trial);
    }

    public async Task<PlanLimitsUsageModel?> GetPlanLimitsUsageAsync(int doctorId)
    {
        var subscription = await GetLatestAsync(doctorId);
        if (subscription == null) return null;

        var plan = await GetPlanAsync(subscription.Plan);

        async Task<PlanLimitUsage> UsageAsync(PlanLimitType type) => new()
        {
            Used = await CountUsedAsync(doctorId, type),
            Limit = GetLimit(plan, type)
        };

        return new PlanLimitsUsageModel
        {
            Plan = (SubscriptionPlan)subscription.Plan,
            Status = (SubscriptionStatus)subscription.Status,
            ExpiresAt = subscription.ExpiresAt,
            IsExpired = IsExpired(subscription),
            Branches = await UsageAsync(PlanLimitType.Branches),
            Assistants = await UsageAsync(PlanLimitType.Assistants),
            Patients = await UsageAsync(PlanLimitType.Patients),
            WhatsAppMessages = await UsageAsync(PlanLimitType.WhatsAppMessages)
        };
    }

    // ── Private helpers ──

    private async Task<Core.Entities.Subscription?> GetLatestAsync(int doctorId) =>
        (await _repository.ListAsync(s => s.FkDoctorId == doctorId && s.Status != (int)SubscriptionStatus.Cancelled))
        .MaxBy(s => s.Id);

    private async Task<SubscriptionPlanEntity> GetPlanAsync(int planId) =>
        await _planRepo.GetByIdAsync(planId) ?? throw new NotFoundException("Subscription plan", planId);

    private static bool IsExpired(Core.Entities.Subscription? subscription) =>
        subscription == null
        || subscription.Status == (int)SubscriptionStatus.Expired
        || subscription.ExpiresAt <= DateTime.UtcNow;

    private static int? GetLimit(SubscriptionPlanEntity plan, PlanLimitType type) => type switch
    {
        PlanLimitType.Branches => plan.BranchesLimit,
        PlanLimitType.Assistants => plan.AssistantsLimit,
        PlanLimitType.Patients => plan.PatientsLimit,
        PlanLimitType.WhatsAppMessages => plan.WhatsAppMessagesLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private Task<int> CountUsedAsync(int doctorId, PlanLimitType type)
    {
        var monthStart = ClinicClock.MonthStartUtc;
        return type switch
        {
            PlanLimitType.Branches => _branchRepo.CountAsync(b => b.FkDoctorId == doctorId && b.IsActive),
            PlanLimitType.Assistants => _assistantRepo.CountAsync(a => a.FkDoctorId == doctorId && a.IsActive),
            PlanLimitType.Patients => _patientRepo.CountAsync(p => p.FkDoctorId == doctorId),
            // Only messages that really went out count
            PlanLimitType.WhatsAppMessages => _waMessageRepo.CountAsync(m => m.FkDoctorId == doctorId && m.SentAt >= monthStart),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
