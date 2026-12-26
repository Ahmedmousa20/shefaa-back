using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class PageTextConfiguration : IEntityTypeConfiguration<PageText>
{
    public void Configure(EntityTypeBuilder<PageText> builder)
    {
        builder.ToTable("page_texts");

        builder.HasIndex(pt => new { pt.FkDoctorId, pt.Language }).IsUnique();

        builder.Property(pt => pt.Language).HasMaxLength(5).HasDefaultValue("ar");
        builder.Property(pt => pt.Bio).HasMaxLength(160);
    }
}
