using Games.Domain.SocialChallengeExecutions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.SocialChallengeExecutions;

internal static class SocialChallengeExecutionConfiguration
{
    public static void ConfigureSocialChallengeExecutions(this ModelBuilder modelBuilder)
    {
        ConfigureSocialChallengeExecution(modelBuilder.Entity<SocialChallengeExecution>());
    }

    private static void ConfigureSocialChallengeExecution(EntityTypeBuilder<SocialChallengeExecution> builder)
    {
        builder.ToTable("SocialChallengeExecutions");
        builder.Property(execution => execution.Id).ValueGeneratedNever();
        builder.HasIndex(execution => new { execution.ChallengeId, execution.Status });

        builder.OwnsMany(execution => execution.Participants, participants =>
        {
            participants.ToTable("SocialChallengeParticipants");
            participants.WithOwner().HasForeignKey("ExecutionId");
            participants.HasKey(participant => participant.Id);
            participants.Property(participant => participant.Id).ValueGeneratedNever();
            participants.HasIndex("ExecutionId", nameof(SocialChallengeParticipant.PlayerId)).IsUnique();
        });

        builder.Navigation(execution => execution.Participants).HasField("_participants");
    }
}
