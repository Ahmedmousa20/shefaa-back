namespace Sehatak.Core.Models;

public class SubscriptionPlanModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public decimal PriceMonthly { get; set; }

    /// <summary>Null while the yearly price isn't set.</summary>
    public decimal? PriceAnnual { get; set; }

    // Null means unlimited
    public int? BranchesLimit { get; set; }
    public int? AssistantsLimit { get; set; }
    public int? PatientsLimit { get; set; }
    public int? WhatsAppMessagesLimit { get; set; }
    public int SortOrder { get; set; }
}
