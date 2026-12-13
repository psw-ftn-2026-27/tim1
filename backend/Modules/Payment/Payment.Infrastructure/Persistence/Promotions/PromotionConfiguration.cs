using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Promotions;

namespace Payment.Infrastructure.Persistence.Promotions;

internal static class PromotionConfiguration
{
    public static void ConfigurePromotions(this ModelBuilder modelBuilder)
    {
        ConfigurePromotion(modelBuilder.Entity<Promotion>());
    }

    private static void ConfigurePromotion(EntityTypeBuilder<Promotion> builder)
    {
        builder.HasIndex(promotion => promotion.OwnerId);
        builder.HasIndex(promotion => promotion.ProductId);

        builder.OwnsOne(promotion => promotion.Period);
        builder.Navigation(promotion => promotion.Period).IsRequired();
    }
}
