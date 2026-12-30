using Games.Domain.GuessingRounds;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.GuessingRounds;

internal static class GuessingRoundConfiguration
{
    public static void ConfigureGuessingRounds(this ModelBuilder modelBuilder)
    {
        ConfigureGuessingRound(modelBuilder.Entity<GuessingRound>());
        ConfigureGuess(modelBuilder.Entity<Guess>());
    }

    // One round per player and day is also kept by a unique index.
    private static void ConfigureGuessingRound(EntityTypeBuilder<GuessingRound> builder)
    {
        builder.ToTable("GuessingRounds");
        builder.HasIndex(round => new { round.PlayerId, round.Date }).IsUnique();
        builder.ComplexProperty(round => round.Secret);
        builder.ComplexProperty(round => round.Arrival);
        builder.HasMany(round => round.Guesses)
            .WithOne()
            .HasForeignKey("GuessingRoundId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(round => round.Guesses).AutoInclude();
    }

    // The unique number stops two guesses sent at once from both counting as the same guess.
    // A guess gets its ID in the constructor, so EF must treat it as new rather than as an existing row.
    private static void ConfigureGuess(EntityTypeBuilder<Guess> builder)
    {
        builder.ToTable("Guesses");
        builder.Property(guess => guess.Id).ValueGeneratedNever();
        builder.HasIndex("GuessingRoundId", nameof(Guess.Number)).IsUnique();
        builder.ComplexProperty(guess => guess.Hint,
            hint => hint.Property(h => h.Ring).HasConversion<string>().HasMaxLength(20));
    }
}
