using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

/// <summary>
/// What a transfer receipt pays for.
/// </summary>
public class PaymentRequestModel
{
    [Required]
    public int? Plan { get; set; }

    [Required, RegularExpression("^(instapay|vodafone_cash)$")]
    public string PaymentMethod { get; set; } = string.Empty;
}
