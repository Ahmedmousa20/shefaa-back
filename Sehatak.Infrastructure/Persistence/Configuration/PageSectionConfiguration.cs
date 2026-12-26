using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class PageSectionConfiguration : IEntityTypeConfiguration<PageSection>
{
    public void Configure(EntityTypeBuilder<PageSection> builder)
    {
        builder.ToTable("page_sections");

        builder.HasIndex(ps => new { ps.FkDoctorId, ps.SectionKey }).IsUnique();

        builder.Property(ps => ps.SectionKey).HasMaxLength(50).IsRequired();
    }
}
