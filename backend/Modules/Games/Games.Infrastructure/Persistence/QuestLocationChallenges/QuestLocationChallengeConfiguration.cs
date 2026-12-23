using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.QuestLocationChallenges;

internal static class QuestLocationChallengeConfiguration
{
    public static void ConfigureQuestLocationChallenges(this ModelBuilder modelBuilder)
    {
        ConfigureChallenge(modelBuilder.Entity<QuestLocationChallenge>());
    }

    private static void ConfigureChallenge(EntityTypeBuilder<QuestLocationChallenge> builder)
    {
        builder.HasIndex(challenge => challenge.QuestId);
        builder.ComplexProperty(challenge => challenge.HiddenLocation);
        builder.HasOne<Quest>().WithMany().HasForeignKey(challenge => challenge.QuestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
