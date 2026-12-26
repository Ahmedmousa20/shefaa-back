using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Subscription;

public interface ISubscriptionService : IGenericService<Core.Entities.Subscription, SubscriptionModel, BaseFilterParams>
{
    Task<SubscriptionModel?> GetCurrentSubscriptionAsync(int doctorId);
    Task UploadReceiptAsync(int doctorId, string receiptUrl);
    Task<bool> CheckPlanLimitAsync(int doctorId, string limitType);
    Task<SubscriptionModel> CreateTrialAsync(int doctorId);
    Task<PlanLimitsUsageModel?> GetPlanLimitsUsageAsync(int doctorId);
}
