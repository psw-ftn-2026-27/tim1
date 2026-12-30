using Games.Domain.GastroChallenges;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.GastroChallenges;

internal static class GastroChallengeConfiguration
{
    public static void ConfigureGastroChallenges(this ModelBuilder modelBuilder)
    {
        ConfigureGastroChallenge(modelBuilder.Entity<GastroChallenge>());
    }

    private static void ConfigureGastroChallenge(EntityTypeBuilder<GastroChallenge> builder)
    {
        builder.ToTable("GastroChallenges");
        builder.ComplexProperty(challenge => challenge.Area, area => area.ComplexProperty(circle => circle.Center));
        builder.ComplexProperty(challenge => challenge.Period);
    }
}
