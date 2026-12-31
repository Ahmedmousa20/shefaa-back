using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Subscription;

public interface ISubscriptionService : IGenericService<Core.Entities.Subscription, SubscriptionModel, BaseFilterParams>
{
    Task<SubscriptionModel?> GetCurrentSubscriptionAsync(int doctorId);
    Task<IEnumerable<SubscriptionPlanModel>> GetPlansAsync();

    /// <summary>How many days a new doctor tries the platform for free.</summary>
    Task<int> GetTrialDaysAsync();

    /// <summary>The accounts that are set up to receive transfers.</summary>
    IReadOnlyList<PaymentAccountModel> GetPaymentAccounts();

    /// <summary>Throws when a receipt for this request can't be accepted.</summary>
    Task EnsureCanPayAsync(int doctorId, PaymentRequestModel request);

    /// <summary>Records what a receipt pays for and leaves it for the admin's review.</summary>
    Task SubmitPaymentAsync(int doctorId, PaymentRequestModel request, string receiptPath);

    /// <summary>Throws when the trial or the paid period is over.</summary>
    Task EnsureActiveAsync(int doctorId);

    /// <summary>Throws when the period is over or the plan has no room for one more.</summary>
    Task EnsureWithinLimitAsync(int doctorId, PlanLimitType limitType);

    Task<SubscriptionModel> CreateTrialAsync(int doctorId);
    Task<PlanLimitsUsageModel?> GetPlanLimitsUsageAsync(int doctorId);
}

public static class PlanLock
{
    /// <summary>Lock name that keeps simultaneous requests from passing a limit together.</summary>
    public static string For(int doctorId) => $"plan-limit:{doctorId}";
}
