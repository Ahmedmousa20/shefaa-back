using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Drug;

public interface IDrugImportService
{
    /// <summary>Adds the new drugs of a CSV file to the shared list and updates the ones already there. It removes nothing.</summary>
    Task<DrugImportModel> ImportAsync(Stream file, string source);

    /// <summary>The same import, from the online source.</summary>
    Task<DrugImportModel> ImportFromSourceAsync();

    /// <summary>True when the last update from the online source is older than the days in the configuration.</summary>
    Task<bool> IsSourceDueAsync();

    Task<DrugCatalogStatusModel> GetStatusAsync();
}
