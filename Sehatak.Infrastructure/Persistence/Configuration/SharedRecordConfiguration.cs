using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class SharedRecordLinkConfiguration : IEntityTypeConfiguration<SharedRecordLink>
{
    public void Configure(EntityTypeBuilder<SharedRecordLink> builder) =>
        builder.HasIndex(l => new { l.FkPatientId, l.OtherPatientId }).IsUnique();
}

public class SharedRecordViewConfiguration : IEntityTypeConfiguration<SharedRecordView>
{
    public void Configure(EntityTypeBuilder<SharedRecordView> builder)
    {
        builder.HasIndex(v => v.OtherPatientId);

        // The log stays
        builder.HasOne(v => v.Doctor).WithMany().HasForeignKey(v => v.FkDoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}
