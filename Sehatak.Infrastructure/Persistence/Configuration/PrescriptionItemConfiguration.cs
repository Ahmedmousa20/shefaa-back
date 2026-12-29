using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class PrescriptionItemConfiguration : IEntityTypeConfiguration<PrescriptionItem>
{
    public void Configure(EntityTypeBuilder<PrescriptionItem> builder)
    {
        // The item keeps its own copy of the name, so losing the drug doesn't lose the prescription
        builder.HasOne(i => i.Drug)
            .WithMany()
            .HasForeignKey(i => i.FkDrugId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
