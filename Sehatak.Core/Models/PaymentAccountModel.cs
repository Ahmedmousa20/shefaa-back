namespace Sehatak.Core.Models;

/// <summary>Where doctors send the money for their plan.</summary>
public class PaymentAccountModel
{
    /// <summary>"instapay" or "vodafone_cash", as in PaymentRequestModel.</summary>
    public string Method { get; set; } = string.Empty;
    public string Account { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
