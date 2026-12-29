using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IDrugRepository : IGenericRepository<Drug>
{
    /// <summary>The drugs whose names have every typed word, the doctor's own ones first. When there are none, the closest spellings.</summary>
    Task<List<Drug>> SearchAsync(string text, int maxResults);

    /// <summary>The shared list, tracked, for an import to change.</summary>
    Task<List<Drug>> GetSharedForUpdateAsync();
}
