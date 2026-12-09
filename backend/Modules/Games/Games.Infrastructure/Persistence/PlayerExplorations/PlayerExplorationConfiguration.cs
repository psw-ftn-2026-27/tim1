using Games.Domain.PlayerExplorations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PlayerExplorations;

internal static class PlayerExplorationConfiguration
{
    public static void ConfigurePlayerExplorations(this ModelBuilder modelBuilder)
    {
        ConfigurePlayerExploration(modelBuilder.Entity<PlayerExploration>());
    }

    // One exploration per player, and one discovery per player and challenge. A new discovery
    // gets its ID from its constructor, so EF must treat a discovery with an ID as new.
    private static void ConfigurePlayerExploration(EntityTypeBuilder<PlayerExploration> builder)
    {
        builder.ToTable("PlayerExplorations");
        builder.HasIndex(exploration => exploration.PlayerId).IsUnique();

        builder.OwnsMany(exploration => exploration.Discoveries, discoveries =>
        {
            discoveries.ToTable("Discoveries");
            discoveries.WithOwner().HasForeignKey("PlayerExplorationId");
            discoveries.HasKey(discovery => discovery.Id);
            discoveries.Property(discovery => discovery.Id).ValueGeneratedNever();
            discoveries.Property(discovery => discovery.ChallengeType).HasConversion<string>().HasMaxLength(20);
            discoveries.HasIndex("PlayerExplorationId", nameof(Discovery.ChallengeId)).IsUnique();
        });

        builder.Navigation(exploration => exploration.Discoveries).HasField("_discoveries");
    }
}
