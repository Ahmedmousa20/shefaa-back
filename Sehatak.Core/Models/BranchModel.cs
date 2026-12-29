namespace Sehatak.Core.Models;

public class BranchModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int? FkCityId { get; set; }
    public string? CityName { get; set; }
    public string? CityNameAr { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public decimal ConsultationFee { get; set; }
    public decimal FollowupFee { get; set; }
    public int ConsultationDuration { get; set; } = 20;
    public int FollowupDuration { get; set; } = 20;
    public DateTime CreationDate { get; set; }

    // Nested working days
    public List<WorkingDayModel>? WorkingDays { get; set; }

    /// <summary>Today's appointments that weren't cancelled. Only filled in the list of the clinic.</summary>
    public int TodayBookingsCount { get; set; }
}
