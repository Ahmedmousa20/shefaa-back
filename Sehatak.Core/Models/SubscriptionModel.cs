using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class SubscriptionModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public SubscriptionPlan Plan { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public SubscriptionStatus Status { get; set; }
    public bool HasReceipt { get; set; }
    public string? PaymentMethod { get; set; }
    public SubscriptionPlan? RequestedPlan { get; set; }
    public BillingCycle? RequestedBillingCycle { get; set; }
    public DateTime? ReceiptRejectedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreationDate { get; set; }

    // Computed usage
    public int BranchesUsed { get; set; }
    public int BranchesLimit { get; set; }
    public int AssistantsUsed { get; set; }
    public int AssistantsLimit { get; set; }
}
