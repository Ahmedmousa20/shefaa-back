using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class MedicalDocumentConfiguration : IEntityTypeConfiguration<MedicalDocument>
{
    public void Configure(EntityTypeBuilder<MedicalDocument> builder)
    {
        builder.Property(d => d.ConcurrencyVersion).IsRowVersion();

        // Medical records stop a patient from being deleted
        builder.HasOne(d => d.Patient)
            .WithMany()
            .HasForeignKey(d => d.FkPatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Doctor)
            .WithMany()
            .HasForeignKey(d => d.FkDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Appointment)
            .WithMany()
            .HasForeignKey(d => d.FkAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(d => d.Assistant)
            .WithMany()
            .HasForeignKey(d => d.FkAssistantId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
