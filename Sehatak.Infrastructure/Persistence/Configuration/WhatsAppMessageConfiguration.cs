using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class WhatsAppMessageConfiguration : IEntityTypeConfiguration<WhatsAppMessage>
{
    public void Configure(EntityTypeBuilder<WhatsAppMessage> builder)
    {
        // One message of each kind for each time of a booking
        builder.HasIndex(m => new { m.FkAppointmentId, m.MessageType, m.AppointmentAt }).IsUnique();

        builder.HasOne(m => m.Appointment)
            .WithMany()
            .HasForeignKey(m => m.FkAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
