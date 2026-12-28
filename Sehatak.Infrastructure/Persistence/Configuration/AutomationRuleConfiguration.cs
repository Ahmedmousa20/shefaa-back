using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class AutomationRuleConfiguration : IEntityTypeConfiguration<AutomationRule>
{
    public void Configure(EntityTypeBuilder<AutomationRule> builder)
    {
        // Checked at the end of a delete, so removing a clinic removes its rules and its texts together
        builder.HasOne(r => r.Template).WithMany().HasForeignKey(r => r.FkTemplateId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(r => r.LiveTemplate).WithMany().HasForeignKey(r => r.FkLiveTemplateId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class WhatsAppTemplateConfiguration : IEntityTypeConfiguration<WhatsAppTemplate>
{
    public void Configure(EntityTypeBuilder<WhatsAppTemplate> builder) => builder.HasIndex(t => new { t.FkDoctorId, t.Name }).IsUnique();
}
