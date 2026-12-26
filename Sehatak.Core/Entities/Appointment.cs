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

    // Navigation
    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    [ForeignKey("FkBranchId")]
    public Branch? Branch { get; set; }

    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
