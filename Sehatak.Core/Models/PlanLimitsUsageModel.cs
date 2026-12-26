using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PlanLimitsUsageModel
{
    public SubscriptionPlan Plan { get; set; }
    public PlanLimitUsage Branches { get; set; } = new();
    public PlanLimitUsage Assistants { get; set; } = new();
    public PlanLimitUsage Patients { get; set; } = new();
    public PlanLimitUsage WhatsAppMessages { get; set; } = new();
}

public class PlanLimitUsage
{
    public int Used { get; set; }

    /// <summary>Null means unlimited.</summary>
    public int? Limit { get; set; }
}
