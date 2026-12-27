namespace Sehatak.Application.Modules.Subscription;

/// <summary>
/// The "PaymentAccounts" section of the configuration. A method without an account isn't offered.
/// </summary>
public class PaymentAccountOptions
{
    public const string Section = "PaymentAccounts";

    public PaymentAccount InstaPay { get; set; } = new();
    public PaymentAccount VodafoneCash { get; set; } = new();
}

public class PaymentAccount
{
    public string Account { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
