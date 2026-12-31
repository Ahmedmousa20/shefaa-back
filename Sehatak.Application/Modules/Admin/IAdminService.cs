using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.Admin;

public interface IAdminService
{
    Task<PaginatedResult<AdminDoctorModel>> GetDoctorsAsync(PagingAndSortingParams paging, AdminDoctorFilterParams filter);
    Task SetDoctorActiveAsync(int doctorId, bool isActive);
    Task<PaginatedResult<AdminSubscriptionModel>> GetSubscriptionsAsync(PagingAndSortingParams paging, AdminSubscriptionFilterParams filter);
    Task ActivateSubscriptionAsync(int subscriptionId, ActivateSubscriptionModel model);
    /// <summary>The trial of the doctors who sign up from now on.</summary>
    Task SetDefaultTrialDaysAsync(int days);
    /// <summary>The whole trial of one doctor, counted from its first day. It can also reopen a trial that ended.</summary>
    Task SetTrialDaysAsync(int subscriptionId, int days);
    Task RejectReceiptAsync(int subscriptionId);
    Task<string?> GetReceiptUrlAsync(int subscriptionId);
}
