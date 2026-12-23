using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Quests;

internal static class QuestConfiguration
{
    public static void ConfigureQuests(this ModelBuilder modelBuilder)
    {
        ConfigureQuest(modelBuilder.Entity<Quest>());
        ConfigureStep(modelBuilder.Entity<QuestStep>());
    }

    private static void ConfigureQuest(EntityTypeBuilder<Quest> builder)
    {
        builder.HasIndex(quest => quest.AuthorId);
        builder.Property(quest => quest.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasMany(quest => quest.Steps).WithOne()
            .HasForeignKey("QuestId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Quiz>().WithOne().HasForeignKey<Quest>(quest => quest.QuizId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureStep(EntityTypeBuilder<QuestStep> builder)
    {
        builder.ToTable("QuestSteps");
        builder.Property(step => step.Id).ValueGeneratedNever();
        builder.HasIndex(step => step.ChallengeId).IsUnique();
        builder.HasOne<QuestLocationChallenge>().WithOne()
            .HasPrincipalKey<QuestLocationChallenge>(challenge => new { challenge.QuestId, challenge.Id })
            .HasForeignKey<QuestStep>("QuestId", nameof(QuestStep.ChallengeId))
            .OnDelete(DeleteBehavior.Restrict);
    }
}
