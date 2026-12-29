using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.Demo;

public interface IDemoRequestService
{
    Task CreateAsync(PublicDemoRequestModel model);
    Task<PaginatedResult<AdminDemoRequestModel>> GetAsync(PagingAndSortingParams paging, AdminDemoRequestFilterParams filter);
    Task SetContactedAsync(int id, bool isContacted);
}
