using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class WhatsAppAccountConfiguration : IEntityTypeConfiguration<WhatsAppAccount>
{
    public void Configure(EntityTypeBuilder<WhatsAppAccount> builder)
    {
        // One number for a clinic, and one clinic for a number
        builder.HasIndex(a => a.FkDoctorId).IsUnique();
        builder.HasIndex(a => a.PhoneNumberId).IsUnique();
    }
}
