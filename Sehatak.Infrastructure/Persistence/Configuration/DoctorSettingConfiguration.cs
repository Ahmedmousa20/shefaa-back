using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class DoctorSettingConfiguration : IEntityTypeConfiguration<DoctorSetting>
{
    public void Configure(EntityTypeBuilder<DoctorSetting> builder)
    {
        builder.ToTable("doctor_settings");

        builder.HasIndex(ds => new { ds.FkDoctorId, ds.SettingKey }).IsUnique();

        builder.Property(ds => ds.SettingKey).HasMaxLength(100).IsRequired();
    }
}
