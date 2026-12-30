using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.ScratchCards;

namespace Payment.Infrastructure.Persistence.ScratchCards;

internal static class ScratchCardConfiguration
{
    public static void ConfigureScratchCards(this ModelBuilder modelBuilder)
    {
        ConfigureScratchCard(modelBuilder.Entity<ScratchCard>());
    }

    private static void ConfigureScratchCard(EntityTypeBuilder<ScratchCard> builder)
    {
        // One card per user and date, also when two requests arrive at once.
        builder.HasIndex(card => new { card.UserId, card.ScratchDate }).IsUnique();
        // One card per piece, so two users who draw at once cannot both get it.
        builder.HasIndex(card => new { card.RewardId, card.PieceNumber }).IsUnique();
    }
}
