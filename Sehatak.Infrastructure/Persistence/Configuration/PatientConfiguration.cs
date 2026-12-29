using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("patients");

        // Not unique: a mother can book for her child with her own number
        builder.HasIndex(p => new { p.FkDoctorId, p.Mobile });

        // Finds the same patient with other doctors
        builder.HasIndex(p => p.Mobile);

        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Mobile).HasMaxLength(20).IsRequired();
        builder.Property(p => p.PatientCode).HasMaxLength(20);
        builder.Property(p => p.ConcurrencyVersion).IsRowVersion();

        builder.HasMany(p => p.ChronicDiseases)
            .WithOne(c => c.Patient)
            .HasForeignKey(c => c.FkPatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Appointments)
            .WithOne(a => a.Patient)
            .HasForeignKey(a => a.FkPatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
