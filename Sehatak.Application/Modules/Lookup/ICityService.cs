using Sehatak.Application.Generic;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Lookup;

public interface ICityService : IGenericService<City, CityModel, CityFilterParams>
{
    Task<IEnumerable<CityModel>> GetActiveAsync();
    Task<IEnumerable<GovernorateModel>> GetGovernoratesAsync();
}
