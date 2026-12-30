using Games.Domain.TastingLogs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TastingLogs;

internal static class TastingLogConfiguration
{
    public static void ConfigureTastingLogs(this ModelBuilder modelBuilder)
    {
        ConfigureTastingLog(modelBuilder.Entity<TastingLog>());
        ConfigureComparison(modelBuilder.Entity<Comparison>());
    }

    // One log per explorer and challenge. The key of a tasting is also the unique index that keeps
    // an entry from being tasted twice with simultaneous requests.
    private static void ConfigureTastingLog(EntityTypeBuilder<TastingLog> builder)
    {
        builder.ToTable("TastingLogs");
        builder.HasIndex(log => new { log.ChallengeId, log.ExplorerId }).IsUnique();
        builder.Ignore(log => log.PendingComparison);

        builder.OwnsMany(log => log.Tastings, tastings =>
        {
            tastings.ToTable("Tastings");
            tastings.WithOwner().HasForeignKey("TastingLogId");
            tastings.HasKey("TastingLogId", nameof(Tasting.EntryId));
        });

        builder.HasMany(log => log.Comparisons)
            .WithOne()
            .HasForeignKey("TastingLogId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(log => log.Comparisons).AutoInclude();
    }

    // A comparison gets its ID from its constructor, so EF must treat a comparison with an ID as new.
    private static void ConfigureComparison(EntityTypeBuilder<Comparison> builder)
    {
        builder.ToTable("Comparisons");
        builder.Property(comparison => comparison.Id).ValueGeneratedNever();
    }
}
