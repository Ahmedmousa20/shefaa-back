namespace Sehatak.Core.FilterParams;

public class SpecialtyFilterParams : BaseFilterParams
{
    /// <summary>Matches the Arabic or the English name.</summary>
    public string? Name { get; set; }
    public bool? IsActive { get; set; }
}

public class CityFilterParams : BaseFilterParams
{
    /// <summary>Matches the Arabic or the English name.</summary>
    public string? Name { get; set; }
    public int? FkGovernorateId { get; set; }
    public bool? IsActive { get; set; }
}
