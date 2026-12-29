using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Public;

/// <summary>
/// Patient-submitted booking from the public page.
/// </summary>
public class PublicBookingModel
{
    [Required, MaxLength(200)]
    public string PatientName { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string PatientMobile { get; set; } = string.Empty;

    [Required]
    public int BranchId { get; set; }

    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required]
    public TimeSpan TimeSlot { get; set; }

    [Required]
    public VisitType VisitType { get; set; }

    public bool WhatsappOptIn { get; set; }
}
