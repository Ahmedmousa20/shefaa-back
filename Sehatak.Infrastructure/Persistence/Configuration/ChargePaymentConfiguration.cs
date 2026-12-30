using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Persistence.Configuration;

public class ChargePaymentConfiguration : IEntityTypeConfiguration<ChargePayment>
{
    public void Configure(EntityTypeBuilder<ChargePayment> builder)
    {
        builder.HasIndex(p => p.PaymentDate);
        builder.Property(p => p.Amount).HasPrecision(10, 2);
        builder.Property(p => p.ConcurrencyVersion).IsRowVersion();

        builder.HasOne(p => p.Charge)
            .WithMany(c => c.Payments)
            .HasForeignKey(p => p.FkChargeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
