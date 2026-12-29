using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasOne(t => t.Doctor)
            .WithMany()
            .HasForeignKey(t => t.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(t => t.Assistant)
            .WithMany()
            .HasForeignKey(t => t.FkAssistantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
