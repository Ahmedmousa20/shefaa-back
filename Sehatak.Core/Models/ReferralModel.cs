namespace Sehatak.Core.Models;

public class ReferralModel
{
    public int Id { get; set; }
    public int FkReferrerDoctorId { get; set; }
    public string ColleagueName { get; set; } = string.Empty;
    public string ColleagueMobile { get; set; } = string.Empty;
    public string? ColleagueSpecialty { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime CreationDate { get; set; }
}
