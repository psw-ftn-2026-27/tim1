using Games.Domain.GastroChallenges;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.GastroChallenges;

internal static class GastroChallengeConfiguration
{
    public static void ConfigureGastroChallenges(this ModelBuilder modelBuilder)
    {
        ConfigureGastroChallenge(modelBuilder.Entity<GastroChallenge>());
        ConfigureEntry(modelBuilder.Entity<ChallengeEntry>());
    }

    private static void ConfigureGastroChallenge(EntityTypeBuilder<GastroChallenge> builder)
    {
        builder.ToTable("GastroChallenges");
        builder.ComplexProperty(challenge => challenge.Area, area => area.ComplexProperty(circle => circle.Center));
        builder.ComplexProperty(challenge => challenge.Period);
        builder.HasMany(challenge => challenge.Entries)
            .WithOne()
            .HasForeignKey("GastroChallengeId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(challenge => challenge.Entries).AutoInclude();
    }

    // The unique index keeps a venue from entering a challenge twice with simultaneous requests. An
    // entry gets its ID from its constructor, so EF must treat an entry with an ID as new.
    private static void ConfigureEntry(EntityTypeBuilder<ChallengeEntry> builder)
    {
        builder.ToTable("GastroChallengeEntries");
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.ComplexProperty(entry => entry.Dish);
        builder.HasIndex("GastroChallengeId", nameof(ChallengeEntry.VenueId)).IsUnique();
    }
}
