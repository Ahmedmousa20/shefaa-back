using Sehatak.Core.Enums;

namespace Sehatak.Core.FilterParams;

public class PatientFilterParams : BaseFilterParams
{
    public override string Schema => "public";

    /// <summary>Part of the name, the mobile number or the patient code.</summary>
    public string? Search { get; set; }

    public string? Name { get; set; }
    public string? Mobile { get; set; }
    public Gender? Gender { get; set; }
    public string? PatientCode { get; set; }
    public bool? HasChronicDisease { get; set; }
}
