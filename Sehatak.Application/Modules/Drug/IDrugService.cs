using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Drug;

public interface IDrugService : IGenericService<Core.Entities.Drug, DrugModel, DrugFilterParams>
{
    /// <summary>Suggestions while the doctor types: the shared drugs and the doctor's own ones.</summary>
    Task<IEnumerable<DrugModel>> SearchAsync(string? text);

    /// <summary>The drug with this exact name. When there is none, it is added to the doctor's own drugs.</summary>
    Task<int> GetOrAddOwnAsync(string name, int doctorId);

    Task SetActiveAsync(int id, bool isActive);
}
