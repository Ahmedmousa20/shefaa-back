using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class SubscriptionPlanModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;

    /// <summary>For the whole length of the plan.</summary>
    public decimal Price { get; set; }

    // Null for the trial
    public int? DurationValue { get; set; }
    public PlanDurationUnit? DurationUnit { get; set; }

    // Null means unlimited
    public int? BranchesLimit { get; set; }
    public int? AssistantsLimit { get; set; }
    public int? PatientsLimit { get; set; }
    public int? WhatsAppMessagesLimit { get; set; }
    public int? AutomationsLimit { get; set; }
}
