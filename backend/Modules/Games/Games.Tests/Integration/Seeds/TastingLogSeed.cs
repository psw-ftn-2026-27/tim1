using Games.Domain.TastingLogs;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

/// <summary>In both challenges the explorer has tasted both dishes and has not chosen the better one.</summary>
internal static class TastingLogSeed
{
    public static readonly TastingLog PendingComparison;
    public static readonly TastingLog PendingComparisonInEndedChallenge;

    static TastingLogSeed()
    {
        var now = DateTime.UtcNow;

        var ongoing = GastroChallengeSeed.OngoingWithTastings;
        PendingComparison = new(ongoing.Id, WellKnownUsers.Explorer);
        PendingComparison.RecordTasting(ongoing.Entries[0].Id, new Dictionary<Guid, int>(), now.AddHours(-2));
        PendingComparison.RecordTasting(ongoing.Entries[1].Id, new Dictionary<Guid, int>(), now.AddHours(-1));

        var ended = GastroChallengeSeed.EndedWithTastings;
        PendingComparisonInEndedChallenge = new(ended.Id, WellKnownUsers.Explorer);
        PendingComparisonInEndedChallenge.RecordTasting(
            ended.Entries[0].Id, new Dictionary<Guid, int>(), ended.Period.EndsAt.AddHours(-2));
        PendingComparisonInEndedChallenge.RecordTasting(
            ended.Entries[1].Id, new Dictionary<Guid, int>(), ended.Period.EndsAt.AddHours(-1));
    }

    public static TastingLog[] All => [PendingComparison, PendingComparisonInEndedChallenge];
}
