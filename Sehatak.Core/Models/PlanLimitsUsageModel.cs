using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PlanLimitsUsageModel
{
    public int Plan { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string PlanNameAr { get; set; } = string.Empty;
    public decimal Price { get; set; }

    /// <summary>Null for the trial.</summary>
    public int? DurationValue { get; set; }
    public PlanDurationUnit? DurationUnit { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime? ExpiresAt { get; set; }

    /// <summary>True stops new bookings, patients, branches and assistants. Stored data stays available.</summary>
    public bool IsExpired { get; set; }

    public PlanLimitUsage Branches { get; set; } = new();
    public PlanLimitUsage Assistants { get; set; } = new();
    public PlanLimitUsage Patients { get; set; } = new();
    public PlanLimitUsage WhatsAppMessages { get; set; } = new();
    public PlanLimitUsage Automations { get; set; } = new();
}

public class PlanLimitUsage
{
    public int Used { get; set; }

    /// <summary>Null means unlimited.</summary>
    public int? Limit { get; set; }
}
