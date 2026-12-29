namespace Sehatak.Core.FilterParams;

public class DrugFilterParams : BaseFilterParams
{
    /// <summary>Matches the Arabic, the English or the generic name.</summary>
    public string? Name { get; set; }
    public bool? IsActive { get; set; }
}
