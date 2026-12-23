using Games.Domain.QuestAttempts;
using Games.Domain.Quests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.QuestAttempts;

internal static class QuestAttemptConfiguration
{
    public static void ConfigureQuestAttempts(this ModelBuilder modelBuilder)
    {
        ConfigureQuestAttempt(modelBuilder.Entity<QuestAttempt>());
    }

    private static void ConfigureQuestAttempt(EntityTypeBuilder<QuestAttempt> builder)
    {
        builder.Property(attempt => attempt.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Quest>().WithMany().HasForeignKey(attempt => attempt.QuestId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(attempt => new { attempt.QuestId, attempt.PlayerId, attempt.StartedAt });
        builder.HasIndex(attempt => new { attempt.QuestId, attempt.PlayerId }).IsUnique()
            .HasFilter("\"Status\" = 'Active'");

        builder.OwnsMany(attempt => attempt.Steps, steps =>
        {
            steps.ToTable("QuestAttemptSteps");
            steps.WithOwner().HasForeignKey("QuestAttemptId");
            steps.HasKey("QuestAttemptId", nameof(QuestAttemptStep.Id));
            steps.Property(step => step.Id).ValueGeneratedNever();
            steps.Property(step => step.Kind).HasConversion<string>().HasMaxLength(20);
            steps.HasIndex("QuestAttemptId", nameof(QuestAttemptStep.Position)).IsUnique();
        });
        builder.Navigation(attempt => attempt.Steps).HasField("_steps");

        builder.OwnsMany(attempt => attempt.Answers, answers =>
        {
            answers.ToTable("QuestAttemptAnswers");
            answers.WithOwner().HasForeignKey("QuestAttemptId");
            answers.HasKey("QuestAttemptId", nameof(QuestQuizAnswer.QuestionId));
        });
        builder.Navigation(attempt => attempt.Answers).HasField("_answers");
    }
}
