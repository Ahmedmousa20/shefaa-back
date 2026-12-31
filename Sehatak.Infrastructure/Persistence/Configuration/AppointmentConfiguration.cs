using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments");

        builder.HasIndex(a => new { a.FkDoctorId, a.AppointmentDate });
        builder.HasIndex(a => new { a.FkBranchId, a.AppointmentDate });
        // The dashboard and the accounts count by these days, and would read every booking of the doctor without them
        builder.HasIndex(a => new { a.FkDoctorId, a.CreationDate });
        builder.HasIndex(a => new { a.FkDoctorId, a.FeePaidOn });

        // Last line of defence against double booking (rows without a time never clash): 5 = cancelled, 6 = no-show
        builder.HasIndex(a => new { a.FkBranchId, a.AppointmentDate, a.TimeSlot })
            .IsUnique()
            .HasFilter("status NOT IN (5, 6)")
            .HasDatabaseName("ux_appointments_reserved_slot");
        builder.Property(a => a.FeeAmount).HasPrecision(10, 2);
        builder.Property(a => a.ConcurrencyVersion).IsRowVersion();

        builder.HasOne(a => a.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.FkPatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Branch)
            .WithMany(b => b.Appointments)
            .HasForeignKey(a => a.FkBranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.SourceAppointment)
            .WithMany(a => a.FollowUps)
            .HasForeignKey(a => a.FkSourceAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.FkDoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
