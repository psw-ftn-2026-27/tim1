using Games.Domain.PlayerProgresses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PlayerProgresses;

internal static class PlayerProgressConfiguration
{
    public static void ConfigurePlayerProgresses(this ModelBuilder modelBuilder)
    {
        ConfigurePlayerProgress(modelBuilder.Entity<PlayerProgress>());
    }

    private static void ConfigurePlayerProgress(EntityTypeBuilder<PlayerProgress> builder)
    {
        builder.ToTable("PlayerProgresses");
        builder.HasIndex(progress => progress.PlayerId).IsUnique();

        builder.OwnsMany(progress => progress.TourRewards, rewards =>
        {
            rewards.ToTable("TourRewards");
            rewards.WithOwner().HasForeignKey("PlayerProgressId");
            rewards.HasKey("PlayerProgressId", nameof(TourReward.TourId));
        });

        builder.Navigation(progress => progress.TourRewards).HasField("_tourRewards");
    }
}
