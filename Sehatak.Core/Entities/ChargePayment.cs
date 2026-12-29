using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>One payment towards a charge. A charge can be paid in many of them.</summary>
[Table("charge_payments")]
public class ChargePayment : TransactionEntityBase
{
    [Column("fk_charge_id")]
    public int FkChargeId { get; set; }

    [Column("amount")]
    public decimal Amount { get; set; }

    /// <summary>The day the money was received.</summary>
    [Column("payment_date")]
    public DateOnly PaymentDate { get; set; }

    [Column("payment_method")]
    public int PaymentMethod { get; set; } // 0=Cash, 1=Electronic

    [MaxLength(500)]
    [Column("notes")]
    public string? Notes { get; set; }

    /// <summary>The file name of the transfer picture or PDF, for an electronic payment.</summary>
    [MaxLength(100)]
    [Column("attachment")]
    public string? Attachment { get; set; }

    // Navigation
    [ForeignKey("FkChargeId")]
    public PatientCharge? Charge { get; set; }
}
