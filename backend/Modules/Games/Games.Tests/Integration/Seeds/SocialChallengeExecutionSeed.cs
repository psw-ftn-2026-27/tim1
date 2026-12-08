using Games.Domain.SocialChallengeExecutions;

namespace Games.Tests.Integration.Seeds;

internal static class SocialChallengeExecutionSeed
{
    public static readonly Guid PlayerWithoutPosition = Guid.NewGuid();
    public static readonly Guid FirstCheckingPlayer = Guid.NewGuid();
    public static readonly Guid SecondCheckingPlayer = Guid.NewGuid();
    public static readonly SocialChallengeExecution StaleAttendance;
    public static readonly SocialChallengeExecution RetiredChallenge;
    public static readonly SocialChallengeExecution WaitingForBothPlayers;
    public static readonly SocialChallengeExecution PreviousWindow;
    public static readonly SocialChallengeExecution ExpiredBeforeStaleAttendance;

    static SocialChallengeExecutionSeed()
    {
        var now = DateTime.UtcNow;
        StaleAttendance = new SocialChallengeExecution(SocialChallengeSeed.ParticipationOpen.Id, now.Date);
        StaleAttendance.Join(PlayerWithoutPosition, now.AddMinutes(-1));
        StaleAttendance.ConfirmPresence(PlayerWithoutPosition, now.AddMinutes(-1));

        ExpiredBeforeStaleAttendance = new SocialChallengeExecution(SocialChallengeSeed.ParticipationOpen.Id,
            now.Date.AddDays(-1));
        ExpiredBeforeStaleAttendance.Join(PlayerWithoutPosition, ExpiredBeforeStaleAttendance.StartedAt);
        ExpiredBeforeStaleAttendance.Expire(now.Date);

        RetiredChallenge = new SocialChallengeExecution(SocialChallengeSeed.RetiredParkRun.Id, now.Date);
        RetiredChallenge.Join(PlayerWithoutPosition, now.Date);

        WaitingForBothPlayers = new SocialChallengeExecution(SocialChallengeSeed.ParticipationThreshold.Id, now.Date);
        WaitingForBothPlayers.Join(FirstCheckingPlayer, now.Date);
        WaitingForBothPlayers.ConfirmPresence(FirstCheckingPlayer, now.AddMinutes(-1));
        WaitingForBothPlayers.Join(SecondCheckingPlayer, now.Date);

        PreviousWindow = new SocialChallengeExecution(SocialChallengeSeed.ParticipationRollover.Id, now.Date.AddDays(-1));
        PreviousWindow.Join(PlayerWithoutPosition, PreviousWindow.StartedAt);
    }

    public static SocialChallengeExecution[] All =>
        [StaleAttendance, RetiredChallenge, WaitingForBothPlayers, PreviousWindow, ExpiredBeforeStaleAttendance];
}
