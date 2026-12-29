using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class WhatsAppMessageConfiguration : IEntityTypeConfiguration<WhatsAppMessage>
{
    public void Configure(EntityTypeBuilder<WhatsAppMessage> builder)
    {
        // One message of each rule for each time of a booking
        builder.HasIndex(m => new { m.FkAppointmentId, m.FkAutomationRuleId, m.AppointmentAt }).IsUnique();

        // Meta reports what happened to a message by this id
        builder.HasIndex(m => m.ProviderMessageId);

        builder.HasOne(m => m.Appointment)
            .WithMany()
            .HasForeignKey(m => m.FkAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        // The log stays when the clinic deletes a rule
        builder.HasOne(m => m.AutomationRule)
            .WithMany()
            .HasForeignKey(m => m.FkAutomationRuleId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
