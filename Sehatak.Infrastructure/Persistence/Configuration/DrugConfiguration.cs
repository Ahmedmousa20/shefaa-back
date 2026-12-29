using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class DrugConfiguration : IEntityTypeConfiguration<Drug>
{
    public void Configure(EntityTypeBuilder<Drug> builder)
    {
        builder.Property(d => d.ConcurrencyVersion).IsRowVersion();

        // Makes a search for any part of a name fast. It needs the pg_trgm extension, which the migration adds.
        builder.HasIndex(d => d.SearchText).HasMethod("gin").HasOperators("gin_trgm_ops");

        builder.HasOne(d => d.Doctor)
            .WithMany()
            .HasForeignKey(d => d.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
