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
    Task RejectReceiptAsync(int subscriptionId);
    Task<string?> GetReceiptUrlAsync(int subscriptionId);
}
