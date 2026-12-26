using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches");

        builder.Property(b => b.Name).HasMaxLength(200).IsRequired();
        builder.Property(b => b.NameAr).HasMaxLength(200);
        builder.Property(b => b.Address).HasMaxLength(500);
        builder.Property(b => b.ConsultationFee).HasPrecision(10, 2);
        builder.Property(b => b.FollowupFee).HasPrecision(10, 2);
        builder.Property(b => b.ConcurrencyVersion).IsRowVersion();

        builder.HasMany(b => b.WorkingDays)
            .WithOne(w => w.Branch)
            .HasForeignKey(w => w.FkBranchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.Appointments)
            .WithOne(a => a.Branch)
            .HasForeignKey(a => a.FkBranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.City)
            .WithMany()
            .HasForeignKey(b => b.FkCityId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
