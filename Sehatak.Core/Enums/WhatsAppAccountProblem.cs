namespace Sehatak.Core.Enums;

public enum WhatsAppAccountProblem
{
    /// <summary>The link expired or the clinic removed it at Meta, so the number has to be linked again.</summary>
    Link = 0,
    /// <summary>The clinic's account at Meta has no working payment method.</summary>
    Payment = 1,
    /// <summary>Meta stopped the account or the number.</summary>
    Restricted = 2
}
