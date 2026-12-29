using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PremiumSubscriptions;

namespace Payment.Infrastructure.Persistence.PremiumSubscriptions;

internal static class PremiumSubscriptionConfiguration
{
    public static void ConfigurePremiumSubscriptions(this ModelBuilder modelBuilder)
    {
        ConfigurePremiumSubscription(modelBuilder.Entity<PremiumSubscription>());
    }

    private static void ConfigurePremiumSubscription(EntityTypeBuilder<PremiumSubscription> builder)
    {
        builder.HasIndex(subscription => subscription.OwnerId).IsUnique();
    }
}
