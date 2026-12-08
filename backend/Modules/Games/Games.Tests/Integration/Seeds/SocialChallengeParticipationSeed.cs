namespace Games.Tests.Integration.Seeds;

internal static class SocialChallengeParticipationSeed
{
    public static object[] All =>
    [
        .. SocialChallengeSeed.ForParticipation,
        .. SocialChallengeExecutionSeed.All,
        ChallengeCompletionSeed.ExplorerSolvedSocialChallenge,
        ChallengeCompletionSeed.ExplorerSolvedOpenSocialChallenge
    ];
}
