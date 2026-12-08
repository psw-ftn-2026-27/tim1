using Games.Domain.ChallengeCompletions;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class ChallengeCompletionSeed
{
    public static readonly ChallengeCompletion ExplorerSolvedMonumentTrail = new(
        WellKnownUsers.Explorer, QuizSeed.PublishedMonumentTrail.Id, ChallengeType.Quiz, DateTime.UtcNow.AddMinutes(-3), 8);

    public static readonly ChallengeCompletion SecondExplorerSolvedSquareHunt = new(
        WellKnownUsers.SecondExplorer,
        LocationChallengeSeed.PublishedSquareHunt.Id,
        ChallengeType.Location,
        LocationChallengeAttemptSeed.SecondExplorersSolvedSquareAttempt.SolvedAt!.Value,
        LocationChallengeSeed.PublishedSquareHunt.ExperiencePoints);

    public static ChallengeCompletion[] All => [ExplorerSolvedMonumentTrail, SecondExplorerSolvedSquareHunt];

    public static readonly ChallengeCompletion ExplorerSolvedSocialChallenge = new(
        WellKnownUsers.Explorer, SocialChallengeSeed.RetiredParkRun.Id, ChallengeType.Social,
        DateTime.UtcNow.AddMinutes(-3), SocialChallengeSeed.RetiredParkRun.ExperiencePoints);

    public static readonly ChallengeCompletion ExplorerSolvedOpenSocialChallenge = new(
        WellKnownUsers.Explorer, SocialChallengeSeed.ParticipationOpen.Id, ChallengeType.Social,
        DateTime.UtcNow.AddMinutes(-3), SocialChallengeSeed.ParticipationOpen.ExperiencePoints);
}
