using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class AppointmentModel
{
    public int Id { get; set; }
    /// <summary>0 while the clinic has to say who the patient is.</summary>
    public int FkPatientId { get; set; }
    public int FkBranchId { get; set; }
    public int FkDoctorId { get; set; }
    public DateTime AppointmentDate { get; set; }
    /// <summary>Null when the patient has a day only.</summary>
    public TimeSpan? TimeSlot { get; set; }
    public int DurationMinutes { get; set; }
    public VisitType VisitType { get; set; }
    public BookingSource BookingSource { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public AppointmentStatus Status { get; set; }
    public bool IsUrgent { get; set; }
    public int? QueueNumber { get; set; }
    public string? Notes { get; set; }
    public decimal? FeeAmount { get; set; }
    /// <summary>Only when saving: the name of an uploaded transfer file. Without it, a stored one stays.</summary>
    public string? PaymentAttachment { get; set; }
    public bool HasPaymentAttachment { get; set; }
    public DateTime CreationDate { get; set; }

    // Computed / joined
    public string? PatientName { get; set; }
    public string? PatientMobile { get; set; }
    public string? BranchName { get; set; }

    /// <summary>What the patient typed online, when the clinic had to say who the patient is.</summary>
    public string? BookedName { get; set; }
    public string? BookedMobile { get; set; }

    /// <summary>Only when adding: the patient agreed to receive WhatsApp messages.</summary>
    public bool WhatsappOptIn { get; set; }

    /// <summary>Only when adding: open a new file even if another patient has the same mobile.</summary>
    public bool IsNewPatient { get; set; }
}
