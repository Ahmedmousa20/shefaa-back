using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class PatientChargeConfiguration : IEntityTypeConfiguration<PatientCharge>
{
    public void Configure(EntityTypeBuilder<PatientCharge> builder)
    {
        builder.HasIndex(c => new { c.FkDoctorId, c.ChargeDate });
        builder.Property(c => c.Amount).HasPrecision(10, 2);
        builder.Property(c => c.ConcurrencyVersion).IsRowVersion();

        // Money records stop a patient from being deleted
        builder.HasOne(c => c.Patient)
            .WithMany(p => p.Charges)
            .HasForeignKey(c => c.FkPatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Doctor)
            .WithMany()
            .HasForeignKey(c => c.FkDoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
