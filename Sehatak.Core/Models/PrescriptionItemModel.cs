using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PrescriptionItemModel
{
    public int Id { get; set; }

    /// <summary>Null for a name that the doctor typed. Saving adds it to the doctor's own drugs.</summary>
    public int? FkDrugId { get; set; }
    public string DrugName { get; set; } = string.Empty;
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public string? Timing { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
    public string? Notes { get; set; }

    // Computed
    public DrugForm Form { get; set; }
}

/// <summary>An earlier version of a prescription that was changed after its visit ended.</summary>
public class PrescriptionChangeModel
{
    public DateTime ChangedAt { get; set; }
    public List<PrescriptionItemModel> Items { get; set; } = [];
    public List<string> Photos { get; set; } = [];
}
