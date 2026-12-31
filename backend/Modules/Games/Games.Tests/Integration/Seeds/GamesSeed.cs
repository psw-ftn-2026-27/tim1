namespace Games.Tests.Integration.Seeds;

internal static class GamesSeed
{
    public static object[] All =>
    [
        .. SocialChallengeSeed.All,
        .. QuizSeed.All,
        .. LocationChallengeSeed.All,
        .. ImageSeed.All,
        .. QuizAttemptSeed.All,
        .. ChallengeCompletionSeed.All,
        .. LocationChallengeAttemptSeed.All,
        .. ExplorationAreaSeed.All,
        .. PlayerExplorationSeed.All,
        .. GastroChallengeSeed.All,
        .. TastingLogSeed.All
    ];
}
