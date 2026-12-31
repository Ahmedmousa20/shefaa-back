using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlanEntity>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlanEntity> builder)
    {
        builder.ToTable("subscription_plans", "lookup");
        builder.Property(p => p.PriceMonthly).HasPrecision(10, 2);
        builder.Property(p => p.PriceAnnual).HasPrecision(10, 2);
        builder.HasData(
            Plan(SubscriptionPlan.Trial, "Trial", "تجربة مجانية", 0, 1, 0, 30, 50, trialDays: 30),
            Plan(SubscriptionPlan.Starter, "Starter", "ستارتر", 499, 1, 1, null, 300),
            Plan(SubscriptionPlan.Pro, "Pro", "برو", 999, 3, 3, null, 1500),
            Plan(SubscriptionPlan.Clinic, "Clinic", "كلينيك", 2499, 10, 15, null, 6000));
    }

    private static SubscriptionPlanEntity Plan(SubscriptionPlan plan, string name, string nameAr,
        decimal priceMonthly, int branches, int assistants, int? patients, int whatsAppMessages, int? trialDays = null) => new()
    {
        Id = (int)plan,
        Name = name,
        NameAr = nameAr,
        PriceMonthly = priceMonthly,
        BranchesLimit = branches,
        AssistantsLimit = assistants,
        PatientsLimit = patients,
        WhatsAppMessagesLimit = whatsAppMessages,
        TrialDays = trialDays,
        SortOrder = (int)plan
    };
}
