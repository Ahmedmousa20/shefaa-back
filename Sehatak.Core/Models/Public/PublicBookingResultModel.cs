using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Public;

/// <summary>
/// What the patient sees after booking. It carries nothing from the stored patient file.
/// </summary>
public class PublicBookingResultModel
{
    public DateTime AppointmentDate { get; set; }
    public TimeSpan? TimeSlot { get; set; }
    public VisitType VisitType { get; set; }
    public AppointmentStatus Status { get; set; }
    public decimal? FeeAmount { get; set; }
}
