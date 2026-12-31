using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("subscriptions")]
public class Subscription : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("plan")]
    public int Plan { get; set; } // The id of a row in lookup.subscription_plans. 0=Trial

    /// <summary>Not used since every plan has its own length, like RequestedBillingCycle. The columns stay until their removal is agreed.</summary>
    [Column("billing_cycle")]
    public int BillingCycle { get; set; } // 0=Monthly, 1=Annual

    [Column("status")]
    public int Status { get; set; } // 0=Trial, 1=Active, 2=PendingReview, 3=Expired, 4=Cancelled

    [MaxLength(500)]
    [Column("receipt_image_url")]
    public string? ReceiptImageUrl { get; set; }

    [MaxLength(50)]
    [Column("payment_method")]
    public string? PaymentMethod { get; set; } // instapay, vodafone_cash

    /// <summary>What the uploaded receipt pays for. The current plan stays until the review.</summary>
    [Column("requested_plan")]
    public int? RequestedPlan { get; set; }

    [Column("requested_billing_cycle")]
    public int? RequestedBillingCycle { get; set; }

    /// <summary>When the last receipt was turned down. Null once another one is sent or a plan is activated.</summary>
    [Column("receipt_rejected_at")]
    public DateTime? ReceiptRejectedAt { get; set; }

    [Column("activated_at")]
    public DateTime? ActivatedAt { get; set; }

    [Column("expires_at")]
    public DateTime? ExpiresAt { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
