using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Receipts;

namespace Payment.Infrastructure.Persistence.Receipts;

internal static class ReceiptConfiguration
{
    public static void ConfigureReceipts(this ModelBuilder modelBuilder)
    {
        ConfigureReceipt(modelBuilder.Entity<Receipt>());
    }

    private static void ConfigureReceipt(EntityTypeBuilder<Receipt> builder)
    {
        builder.Property(receipt => receipt.Number).HasMaxLength(20);
        builder.HasIndex(receipt => receipt.Number).IsUnique();
        builder.HasIndex(receipt => receipt.BuyerId);
        builder.Property(receipt => receipt.CouponCode).HasMaxLength(20);

        builder.OwnsMany(receipt => receipt.Lines, lines =>
        {
            lines.ToTable("ReceiptLines");
            lines.Property(line => line.Name).HasMaxLength(200);

            lines.OwnsOne(line => line.Reference, reference =>
            {
                reference.Property(entity => entity.EntityType).HasConversion<string>().HasMaxLength(20);
            });
        });
    }
}
