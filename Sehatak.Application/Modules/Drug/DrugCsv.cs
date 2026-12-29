using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Sehatak.Core.Common;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Drug;

public record DrugCsvRow(
    int RowNumber, string? NameEn, string? NameAr, string? GenericName, DrugForm Form, string? Strength, string? Manufacturer);

/// <summary>Reads a drug list from a CSV file whose first line has the names of the columns, in any order.</summary>
public static class DrugCsv
{
    // The first name is ours. The others are the ones used by the online list.
    private static readonly string[] NameEn = ["trade_name_en", "name"];
    private static readonly string[] NameAr = ["trade_name_ar", "arabic"];
    private static readonly string[] GenericName = ["generic_name", "active"];
    private static readonly string[] Form = ["form"];
    private static readonly string[] Strength = ["strength"];
    private static readonly string[] Manufacturer = ["manufacturer", "company"];

    public static async Task<List<DrugCsvRow>> ReadAsync(Stream file)
    {
        var text = await ReadTextAsync(file);
        var headerLine = text.Split('\n', 2)[0];
        var settings = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            // Excel writes ";" in some languages
            Delimiter = headerLine.Contains(';') ? ";" : ",",
            PrepareHeaderForMatch = args => args.Header.Trim().ToLowerInvariant(),
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null,
            BadDataFound = null
        };

        using var csv = new CsvReader(new StringReader(text), settings);
        if (!await csv.ReadAsync() || !csv.ReadHeader() || !HasColumn(csv, NameEn) && !HasColumn(csv, NameAr))
            throw new BusinessValidationException("The file has no column for the drug names.", "DRUG.FILE_NO_NAMES");

        var rows = new List<DrugCsvRow>();
        while (await csv.ReadAsync())
        {
            var nameEn = CapitalizeFirst(Get(csv, NameEn));
            var nameAr = Get(csv, NameAr);
            var form = DrugText.FindForm(Get(csv, Form));
            if (form == DrugForm.Other) form = DrugText.FindForm(nameEn);
            if (form == DrugForm.Other) form = DrugText.FindForm(nameAr);

            rows.Add(new DrugCsvRow(csv.Parser.RawRow, nameEn, nameAr,
                Get(csv, GenericName), form, Get(csv, Strength), Get(csv, Manufacturer)));
        }

        return rows;
    }

    private static async Task<string> ReadTextAsync(Stream file)
    {
        try
        {
            using var reader = new StreamReader(file, new UTF8Encoding(false, throwOnInvalidBytes: true));
            return await reader.ReadToEndAsync();
        }
        catch (DecoderFallbackException)
        {
            // Another encoding would turn the Arabic names into question marks
            throw new BusinessValidationException("Save the file as CSV UTF-8.", "DRUG.FILE_NOT_UTF8");
        }
    }

    private static bool HasColumn(CsvReader csv, string[] names) =>
        csv.HeaderRecord!.Any(header => names.Contains(header.Trim().ToLowerInvariant()));

    private static string? Get(CsvReader csv, string[] names)
    {
        foreach (var name in names)
        {
            if (csv.TryGetField<string>(name, out var value) && !string.IsNullOrWhiteSpace(value))
                return value;
        }

        return null;
    }

    private static string? CapitalizeFirst(string? text) =>
        text == null ? null : char.ToUpperInvariant(text[0]) + text[1..];
}
