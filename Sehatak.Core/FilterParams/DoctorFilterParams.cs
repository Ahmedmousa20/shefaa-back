namespace Sehatak.Core.FilterParams;

public class DoctorFilterParams : BaseFilterParams
{
    public override string Schema => "public";

    public string? DisplayName { get; set; }
    public string? Email { get; set; }
    public int? SpecialtyId { get; set; }
    public bool? IsActive { get; set; }
}
