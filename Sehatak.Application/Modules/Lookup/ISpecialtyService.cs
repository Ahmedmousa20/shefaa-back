using Sehatak.Application.Generic;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Lookup;

public interface ISpecialtyService : IGenericService<Specialty, SpecialtyModel, SpecialtyFilterParams>
{
    Task<IEnumerable<SpecialtyModel>> GetActiveAsync();
}
