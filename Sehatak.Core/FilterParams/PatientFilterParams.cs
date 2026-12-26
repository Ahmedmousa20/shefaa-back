using Sehatak.Core.Enums;

namespace Sehatak.Core.FilterParams;

public class PatientFilterParams : BaseFilterParams
{
    public override string Schema => "public";

    public string? Name { get; set; }
    public string? Mobile { get; set; }
    public Gender? Gender { get; set; }
    public string? PatientCode { get; set; }
    public bool? HasChronicDisease { get; set; }
}
