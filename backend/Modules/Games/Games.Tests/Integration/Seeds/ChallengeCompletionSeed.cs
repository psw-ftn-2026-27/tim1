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

    // The conqueror solved the three old town challenges, the landmark walk last.
    public static readonly ChallengeCompletion ConquerorSolvedOldTownHunt = new(
        PlayerExplorationSeed.OldTownConqueror, LocationChallengeSeed.PublishedOldTownHunt.Id, ChallengeType.Location,
        DateTime.UtcNow.AddHours(-4), LocationChallengeSeed.PublishedOldTownHunt.ExperiencePoints);

    public static readonly ChallengeCompletion ConquerorSolvedSquareHunt = new(
        PlayerExplorationSeed.OldTownConqueror, LocationChallengeSeed.PublishedSquareHunt.Id, ChallengeType.Location,
        DateTime.UtcNow.AddHours(-3), LocationChallengeSeed.PublishedSquareHunt.ExperiencePoints);

    public static readonly ChallengeCompletion ConquerorSolvedLandmarkWalk = new(
        PlayerExplorationSeed.OldTownConqueror, QuizSeed.PublishedLandmarkWalk.Id, ChallengeType.Quiz,
        DateTime.UtcNow.AddHours(-2), QuizSeed.PublishedLandmarkWalk.ExperiencePoints);

    public static ChallengeCompletion[] All =>
    [
        ExplorerSolvedMonumentTrail, SecondExplorerSolvedSquareHunt,
        ConquerorSolvedOldTownHunt, ConquerorSolvedSquareHunt, ConquerorSolvedLandmarkWalk
    ];

    public static readonly ChallengeCompletion ExplorerSolvedSocialChallenge = new(
        WellKnownUsers.Explorer, SocialChallengeSeed.RetiredParkRun.Id, ChallengeType.Social,
        DateTime.UtcNow.AddMinutes(-3), SocialChallengeSeed.RetiredParkRun.ExperiencePoints);

    public static readonly ChallengeCompletion ExplorerSolvedOpenSocialChallenge = new(
        WellKnownUsers.Explorer, SocialChallengeSeed.ParticipationOpen.Id, ChallengeType.Social,
        DateTime.UtcNow.AddMinutes(-3), SocialChallengeSeed.ParticipationOpen.ExperiencePoints);
}
