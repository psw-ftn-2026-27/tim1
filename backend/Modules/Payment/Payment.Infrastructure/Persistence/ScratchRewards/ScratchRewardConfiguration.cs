using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.ScratchRewards;

namespace Payment.Infrastructure.Persistence.ScratchRewards;

internal static class ScratchRewardConfiguration
{
    public static void ConfigureScratchRewards(this ModelBuilder modelBuilder)
    {
        ConfigureScratchReward(modelBuilder.Entity<ScratchReward>());
    }

    private static void ConfigureScratchReward(EntityTypeBuilder<ScratchReward> builder)
    {
        builder.HasIndex(reward => reward.OwnerId);
        // One reward that is not withdrawn per tour and date, also when two requests arrive at once.
        builder.HasIndex(reward => new { reward.ProductId, reward.ScratchDate })
            .IsUnique()
            .HasFilter("\"WithdrawnOn\" IS NULL");
    }
}
