using Sehatak.Core.Enums;

namespace Sehatak.Application.Constants;

public static class PlanLimits
{
    public static readonly Dictionary<SubscriptionPlan, PlanConfig> Plans = new()
    {
        [SubscriptionPlan.Trial] = new(Branches: 1, Assistants: 0, Patients: 30, WhatsAppMessages: 50, PriceMonthly: 0),
        [SubscriptionPlan.Starter] = new(Branches: 1, Assistants: 1, Patients: int.MaxValue, WhatsAppMessages: 300, PriceMonthly: 499),
        [SubscriptionPlan.Pro] = new(Branches: 3, Assistants: 3, Patients: int.MaxValue, WhatsAppMessages: 1500, PriceMonthly: 999),
        [SubscriptionPlan.Clinic] = new(Branches: 10, Assistants: 15, Patients: int.MaxValue, WhatsAppMessages: 6000, PriceMonthly: 2499),
    };

    public static PlanConfig GetConfig(SubscriptionPlan plan) =>
        Plans.TryGetValue(plan, out var config) ? config : Plans[SubscriptionPlan.Trial];
}

public record PlanConfig(
    int Branches,
    int Assistants,
    int Patients,
    int WhatsAppMessages,
    decimal PriceMonthly);
