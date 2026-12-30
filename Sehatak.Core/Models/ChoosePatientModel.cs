namespace Sehatak.Core.Models;

/// <summary>The clinic's answer about an online booking whose mobile is registered under another name.</summary>
public class ChoosePatientModel
{
    /// <summary>The registered patient the booking is for. Null opens a new file.</summary>
    public int? PatientId { get; set; }
}
