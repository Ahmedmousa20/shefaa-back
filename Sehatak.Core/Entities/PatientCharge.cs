using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>Work that a patient pays for besides the visit fee, such as a filling or braces.</summary>
[Table("patient_charges")]
public class PatientCharge : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    [MaxLength(200)]
    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("amount")]
    public decimal Amount { get; set; }

    /// <summary>The day the work was done.</summary>
    [Column("charge_date")]
    public DateOnly ChargeDate { get; set; }

    [MaxLength(500)]
    [Column("notes")]
    public string? Notes { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    public ICollection<ChargePayment> Payments { get; set; } = new List<ChargePayment>();
}
