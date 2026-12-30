namespace Sehatak.Core.Models;

/// <summary>The clinic's answer about an online booking whose mobile is registered under another name.</summary>
public class ChoosePatientModel
{
    /// <summary>The registered patient the booking is for. Null opens a new file.</summary>
    public int? PatientId { get; set; }
}

/// <summary>Corrects who a booking is for: a registered patient, or (without PatientId) a new one with this name and mobile.</summary>
public class ChangePatientModel
{
    public int? PatientId { get; set; }
    public string? PatientName { get; set; }
    public string? PatientMobile { get; set; }
}
