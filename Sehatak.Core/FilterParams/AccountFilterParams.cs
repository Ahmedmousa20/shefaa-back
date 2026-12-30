namespace Sehatak.Core.FilterParams;

public class AccountFilterParams
{
    /// <summary>Part of the name, the mobile number or the patient code.</summary>
    public string? Search { get; set; }

    /// <summary>Only the patients who still owe money.</summary>
    public bool OnlyOwing { get; set; }
}
