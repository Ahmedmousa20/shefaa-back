using AutoMapper;
using Microsoft.Extensions.Options;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Core.Common;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Subscription;

public class SubscriptionService : GenericService<Core.Entities.Subscription, SubscriptionModel, IGenericRepository<Core.Entities.Subscription>, BaseFilterParams>, ISubscriptionService
{
    private readonly IGenericRepository<Core.Entities.Branch> _branchRepo;
    private readonly IGenericRepository<Core.Entities.Assistant> _assistantRepo;
    private readonly IGenericRepository<Core.Entities.WhatsAppMessage> _waMessageRepo;
    private readonly IGenericRepository<Core.Entities.Patient> _patientRepo;
    private readonly IGenericRepository<Core.Entities.AutomationRule> _ruleRepo;
    private readonly IGenericRepository<SubscriptionPlanEntity> _planRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaymentAccountOptions _accounts;

    public SubscriptionService(
        IGenericRepository<Core.Entities.Subscription> repository,
        IGenericRepository<Core.Entities.Branch> branchRepo,
        IGenericRepository<Core.Entities.Assistant> assistantRepo,
        IGenericRepository<Core.Entities.WhatsAppMessage> waMessageRepo,
        IGenericRepository<Core.Entities.Patient> patientRepo,
        IGenericRepository<Core.Entities.AutomationRule> ruleRepo,
        IGenericRepository<SubscriptionPlanEntity> planRepo,
        IUnitOfWork unitOfWork,
        IOptions<PaymentAccountOptions> accounts,
        IMapper mapper)
        : base(repository, mapper)
    {
        _branchRepo = branchRepo;
        _assistantRepo = assistantRepo;
        _waMessageRepo = waMessageRepo;
        _patientRepo = patientRepo;
        _ruleRepo = ruleRepo;
        _planRepo = planRepo;
        _unitOfWork = unitOfWork;
        _accounts = accounts.Value;
    }

    public async Task<SubscriptionModel?> GetCurrentSubscriptionAsync(int doctorId)
    {
        var subscription = await GetLatestAsync(doctorId);
        if (subscription == null) return null;

        var model = _mapper.Map<SubscriptionModel>(subscription);
        if (subscription.RequestedPlan is { } requested)
        {
            var plan = await GetPlanAsync(requested);
            model.RequestedPlanName = plan.Name;
            model.RequestedPlanNameAr = plan.NameAr;
        }
        return model;
    }

    public async Task<IEnumerable<SubscriptionPlanModel>> GetPlansAsync()
    {
        var plans = await _planRepo.ListAsync(p => p.IsActive && p.Id != (int)SubscriptionPlan.Trial);
        return _mapper.Map<IEnumerable<SubscriptionPlanModel>>(plans.OrderBy(p => p.Price).ThenBy(p => p.SortOrder));
    }

    public async Task<int> GetTrialDaysAsync() =>
        (await GetPlanAsync((int)SubscriptionPlan.Trial)).TrialDays
            ?? throw new InvalidOperationException("The trial has no length in lookup.subscription_plans.");

    public IReadOnlyList<PaymentAccountModel> GetPaymentAccounts() =>
        new[] { ("instapay", _accounts.InstaPay), ("vodafone_cash", _accounts.VodafoneCash) }
            .Where(method => !string.IsNullOrWhiteSpace(method.Item2.Account))
            .Select(method => new PaymentAccountModel { Method = method.Item1, Account = method.Item2.Account.Trim(), Name = method.Item2.Name.Trim() })
            .ToList();

    public async Task EnsureCanPayAsync(int doctorId, PaymentRequestModel request)
    {
        if (request.Plan == (int)SubscriptionPlan.Trial || !await _planRepo.AnyAsync(p => p.Id == request.Plan && p.IsActive))
            throw new BusinessValidationException("Choose a paid plan.", "PLAN.INVALID_CHOICE");
        if (GetPaymentAccounts().All(account => account.Method != request.PaymentMethod))
            throw new BusinessValidationException("This payment method isn't set up.", "PLAN.METHOD_NOT_AVAILABLE");

        // A second receipt would replace the first one before anyone saw it
        if ((await GetLatestAsync(doctorId))?.Status == (int)SubscriptionStatus.PendingReview)
            throw new ConflictException("A receipt is already under review.", "PLAN.ALREADY_PENDING");
    }

    public Task SubmitPaymentAsync(int doctorId, PaymentRequestModel request, string receiptPath) =>
        _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await EnsureCanPayAsync(doctorId, request);

            var subscription = await GetLatestAsync(doctorId)
                ?? throw new NotFoundException($"No subscription found for doctor {doctorId}.");

            subscription.ReceiptImageUrl = receiptPath;
            subscription.RequestedPlan = request.Plan;
            subscription.PaymentMethod = request.PaymentMethod;
            subscription.ReceiptRejectedAt = null;
            subscription.Status = (int)SubscriptionStatus.PendingReview;

            _repository.Update(subscription);
            return await _repository.SaveChangesAsync();
        }, $"subscription:{doctorId}");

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
            Status = (int)SubscriptionStatus.Trial,
            ActivatedAt = now,
            ExpiresAt = now.AddDays(await GetTrialDaysAsync())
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
            Plan = plan.Id,
            PlanName = plan.Name,
            PlanNameAr = plan.NameAr,
            Price = plan.Price,
            DurationValue = plan.DurationValue,
            DurationUnit = (PlanDurationUnit?)plan.DurationUnit,
            Status = (SubscriptionStatus)subscription.Status,
            ExpiresAt = subscription.ExpiresAt,
            IsExpired = IsExpired(subscription),
            Branches = await UsageAsync(PlanLimitType.Branches),
            Assistants = await UsageAsync(PlanLimitType.Assistants),
            Patients = await UsageAsync(PlanLimitType.Patients),
            WhatsAppMessages = await UsageAsync(PlanLimitType.WhatsAppMessages),
            Automations = await UsageAsync(PlanLimitType.Automations)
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
        PlanLimitType.Automations => plan.AutomationsLimit,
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
            // A rule that is off doesn't count
            PlanLimitType.Automations => _ruleRepo.CountAsync(r => r.FkDoctorId == doctorId && r.ActiveSince != null),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
