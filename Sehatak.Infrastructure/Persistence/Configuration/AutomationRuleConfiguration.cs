using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class AutomationRuleConfiguration : IEntityTypeConfiguration<AutomationRule>
{
    public void Configure(EntityTypeBuilder<AutomationRule> builder)
    {
        builder.HasOne(r => r.Template).WithMany().HasForeignKey(r => r.FkTemplateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.LiveTemplate).WithMany().HasForeignKey(r => r.FkLiveTemplateId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class WhatsAppTemplateConfiguration : IEntityTypeConfiguration<WhatsAppTemplate>
{
    public void Configure(EntityTypeBuilder<WhatsAppTemplate> builder) => builder.HasIndex(t => t.Name).IsUnique();
}
