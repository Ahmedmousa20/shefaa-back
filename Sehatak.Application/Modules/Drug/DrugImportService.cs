using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Drug;

public class DrugImportService(
    IDrugRepository drugs,
    IGenericRepository<DrugImport> imports,
    IUnitOfWork unitOfWork,
    IHttpClientFactory httpClientFactory,
    DrugSourceOptions options,
    IMapper mapper) : IDrugImportService
{
    public const string HttpClientName = "drug-source";
    private const int MaxReportedErrors = 100;

    public async Task<DrugImportModel> ImportAsync(Stream file, string source)
    {
        var rows = await DrugCsv.ReadAsync(file);
        // The lock keeps two imports from adding the same drugs twice
        return await unitOfWork.ExecuteInTransactionAsync(() => SaveAsync(rows, source), "drug-import");
    }

    public async Task<DrugImportModel> ImportFromSourceAsync()
    {
        if (!options.HasSource)
            throw new BusinessValidationException("No online source is set.", "DRUG.NO_SOURCE");

        try
        {
            using var client = httpClientFactory.CreateClient(HttpClientName);
            using var file = new MemoryStream(await client.GetByteArrayAsync(options.SourceUrl));
            return await ImportAsync(file, options.SourceUrl!);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            throw new BusinessValidationException("The online source didn't answer.", "DRUG.SOURCE_DOWN");
        }
    }

    public async Task<bool> IsSourceDueAsync()
    {
        var oldest = DateTime.UtcNow.AddDays(-options.UpdateEveryDays);
        return !await imports.AnyAsync(i => i.Source == options.SourceUrl && i.CreationDate > oldest);
    }

    public async Task<DrugCatalogStatusModel> GetStatusAsync() => new()
    {
        SourceUrl = options.HasSource ? options.SourceUrl : null,
        LastImport = mapper.Map<DrugImportModel>(await imports.GetAll().AsNoTracking().OrderByDescending(i => i.Id).FirstOrDefaultAsync())
    };

    private async Task<DrugImportModel> SaveAsync(List<DrugCsvRow> rows, string source)
    {
        var stored = new Dictionary<string, Core.Entities.Drug>();
        foreach (var drug in await drugs.GetSharedForUpdateAsync())
            stored.TryAdd(Key(drug.TradeNameEn ?? drug.TradeNameAr, drug.Form, drug.Strength, drug.Manufacturer), drug);

        var import = new DrugImport { Source = source };
        var errors = new List<DrugImportError>();
        var seen = new HashSet<string>();

        foreach (var row in rows)
        {
            var key = Key(row.NameEn ?? row.NameAr, (int)row.Form, row.Strength, row.Manufacturer);
            var problem = FindProblem(row) ?? (seen.Add(key) ? null : "DRUG.ROW_REPEATED");
            if (problem != null)
            {
                import.Rejected++;
                if (errors.Count < MaxReportedErrors) errors.Add(new DrugImportError { Row = row.RowNumber, Reason = problem });
                continue;
            }

            if (!stored.TryGetValue(key, out var drug))
            {
                drug = new Core.Entities.Drug { Form = (int)row.Form, Strength = row.Strength, Manufacturer = row.Manufacturer };
                await drugs.AddAsync(drug);
                import.Added++;
            }
            else if (drug.TradeNameEn == row.NameEn && drug.TradeNameAr == row.NameAr && drug.GenericName == row.GenericName)
            {
                continue;
            }
            else
            {
                import.Updated++;
            }

            drug.TradeNameEn = row.NameEn;
            drug.TradeNameAr = row.NameAr;
            drug.GenericName = row.GenericName;
            drug.SearchText = DrugText.BuildSearchText(row.NameEn, row.NameAr, row.GenericName);
        }

        await imports.AddAsync(import);
        await imports.SaveChangesAsync();

        var result = mapper.Map<DrugImportModel>(import);
        result.Errors = errors;
        return result;
    }

    private static string? FindProblem(DrugCsvRow row)
    {
        if (row.NameEn == null && row.NameAr == null) return "DRUG.ROW_NO_NAME";

        var isTooLong = row.NameEn?.Length > 200 || row.NameAr?.Length > 200 || row.GenericName?.Length > 1000
            || row.Strength?.Length > 100 || row.Manufacturer?.Length > 200;
        return isTooLong ? "DRUG.ROW_TOO_LONG" : null;
    }

    // What makes two rows the same drug
    private static string Key(string? name, int form, string? strength, string? manufacturer) =>
        $"{DrugText.Normalize(name)}|{form}|{DrugText.Normalize(strength)}|{DrugText.Normalize(manufacturer)}";
}
