using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("appointments")]
public class Appointment : TransactionEntityBase
{
    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    [Column("fk_branch_id")]
    public int FkBranchId { get; set; }

    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("appointment_date")]
    public DateOnly AppointmentDate { get; set; }

    [Column("time_slot")]
    public TimeOnly TimeSlot { get; set; }

    [Column("visit_type")]
    public int VisitType { get; set; } // 0=Consultation, 1=FollowUp

    [Column("booking_source")]
    public int BookingSource { get; set; } // 0=Online, 1=Phone, 2=WalkIn

    [Column("payment_method")]
    public int PaymentMethod { get; set; } // 0=Cash, 1=Electronic

    [Column("payment_status")]
    public int PaymentStatus { get; set; } // 0=Unpaid, 1=Paid

    /// <summary>The day the fee was collected. Null while it's unpaid.</summary>
    [Column("fee_paid_on")]
    public DateOnly? FeePaidOn { get; set; }

    /// <summary>The file name of the transfer picture or PDF, for a fee paid electronically.</summary>
    [MaxLength(100)]
    [Column("payment_attachment")]
    public string? PaymentAttachment { get; set; }

    [Column("status")]
    public int Status { get; set; } // 0=Pending, 1=Confirmed, 2=CheckedIn, 3=WithDoctor, 4=Completed, 5=Cancelled, 6=NoShow

    [Column("is_urgent")]
    public bool IsUrgent { get; set; }

    [Column("queue_number")]
    public int? QueueNumber { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("fee_amount")]
    public decimal? FeeAmount { get; set; }

    /// <summary>Length of the visit when it was booked, so a later change of the branch durations doesn't move it.</summary>
    [Column("duration_minutes")]
    public int DurationMinutes { get; set; } = 20;

    /// <summary>False for a walk-in without a slot, which joins the queue and blocks no time.</summary>
    [Column("reserves_slot")]
    public bool ReservesSlot { get; set; } = true;

    /// <summary>For a follow-up that the doctor set while writing a visit: the appointment of that visit.</summary>
    [Column("fk_source_appointment_id")]
    public int? FkSourceAppointmentId { get; set; }

    // Navigation
    [ForeignKey("FkSourceAppointmentId")]
    public Appointment? SourceAppointment { get; set; }

    public ICollection<Appointment> FollowUps { get; set; } = new List<Appointment>();

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    [ForeignKey("FkBranchId")]
    public Branch? Branch { get; set; }

    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
