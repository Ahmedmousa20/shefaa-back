using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("doctors");

        builder.HasIndex(d => d.Slug).IsUnique();
        builder.HasIndex(d => d.Email).IsUnique();

        builder.Property(d => d.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Email).HasMaxLength(200).IsRequired();
        builder.Property(d => d.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(d => d.Slug).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Whatsapp).HasMaxLength(20).IsRequired();
        builder.Property(d => d.Phone).HasMaxLength(20);
        builder.Property(d => d.AcademicTitle).HasMaxLength(200);
        builder.Property(d => d.PhotoUrl).HasMaxLength(500);
        builder.Property(d => d.FacebookUrl).HasMaxLength(500);
        builder.Property(d => d.InstagramUrl).HasMaxLength(500);
        builder.Property(d => d.ConcurrencyVersion).IsRowVersion();

        // Relationships
        builder.HasMany(d => d.Branches)
            .WithOne(b => b.Doctor)
            .HasForeignKey(b => b.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.Patients)
            .WithOne(p => p.Doctor)
            .HasForeignKey(p => p.FkDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Appointments)
            .WithOne(a => a.Doctor)
            .HasForeignKey(a => a.FkDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Assistants)
            .WithOne(a => a.Doctor)
            .HasForeignKey(a => a.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.Qualifications)
            .WithOne(q => q.Doctor)
            .HasForeignKey(q => q.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.Services)
            .WithOne(s => s.Doctor)
            .HasForeignKey(s => s.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.PortfolioItems)
            .WithOne(p => p.Doctor)
            .HasForeignKey(p => p.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.PageSections)
            .WithOne(ps => ps.Doctor)
            .HasForeignKey(ps => ps.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.PageTexts)
            .WithOne(pt => pt.Doctor)
            .HasForeignKey(pt => pt.FkDoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Specialty)
            .WithMany()
            .HasForeignKey(d => d.FkSpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
