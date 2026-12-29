using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class DrugModel
{
    public int Id { get; set; }

    /// <summary>Null for the shared list.</summary>
    public int? FkDoctorId { get; set; }
    public string? TradeNameEn { get; set; }
    public string? TradeNameAr { get; set; }
    public string? GenericName { get; set; }
    public DrugForm Form { get; set; }
    public string? Strength { get; set; }
    public string? Manufacturer { get; set; }
    public bool IsActive { get; set; }
}

public class DrugImportModel
{
    public DateTime CreationDate { get; set; }
    public string Source { get; set; } = string.Empty;
    public int Added { get; set; }
    public int Updated { get; set; }
    public int Rejected { get; set; }

    /// <summary>The first refused rows, only in the answer to the import itself.</summary>
    public List<DrugImportError> Errors { get; set; } = [];
}

public class DrugImportError
{
    /// <summary>The line in the file, as a spreadsheet numbers it.</summary>
    public int Row { get; set; }

    /// <summary>A translation key.</summary>
    public string Reason { get; set; } = string.Empty;
}

public class DrugCatalogStatusModel
{
    /// <summary>The address the list updates itself from, or null when only files update it.</summary>
    public string? SourceUrl { get; set; }
    public DrugImportModel? LastImport { get; set; }
}
