using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

/// <summary>
/// What a transfer receipt pays for.
/// </summary>
public class PaymentRequestModel
{
    [Required]
    public SubscriptionPlan? Plan { get; set; }

    [Required]
    public BillingCycle? BillingCycle { get; set; }

    [Required, RegularExpression("^(instapay|vodafone_cash)$")]
    public string PaymentMethod { get; set; } = string.Empty;
}
