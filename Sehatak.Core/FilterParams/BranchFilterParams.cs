namespace Sehatak.Core.FilterParams;

public class BranchFilterParams : BaseFilterParams
{
    public override string Schema => "public";

    public string? Name { get; set; }
    public int? CityId { get; set; }
    public bool? IsActive { get; set; }
}
