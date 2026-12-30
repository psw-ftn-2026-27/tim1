using Payment.Domain.ScratchRewards;

namespace Payment.Tests.Integration.Seeds;

/// <summary>
/// The upcoming rewards lie two weeks ahead, past the date a new reward gets, so offering one in a
/// test never runs into them.
/// </summary>
internal static class ScratchRewardSeed
{
    /// <summary>A reward of the demo tour whose day has not started yet.</summary>
    public static readonly ScratchReward UpcomingReward;

    /// <summary>A reward of the demo tour whose day has started and passed.</summary>
    public static readonly ScratchReward StartedReward;

    /// <summary>An upcoming reward the demo explorer does not own.</summary>
    public static readonly ScratchReward AnotherOwnersReward;

    /// <summary>A reward of the forgotten owner's tour for today, with the first of its ten pieces given.</summary>
    public static readonly ScratchReward TodaysReward;

    static ScratchRewardSeed()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        UpcomingReward = new ScratchReward(
            DemoUsers.Explorer, ProductSeed.DemoExplorersTour.Id, 20, 10, today.AddDays(14));

        StartedReward = new ScratchReward(
            DemoUsers.Explorer, ProductSeed.DemoExplorersTour.Id, 30, 5, today.AddDays(-7));

        AnotherOwnersReward = new ScratchReward(
            ProductSeed.TourOfAForgottenOwner.OwnerId, ProductSeed.TourOfAForgottenOwner.Id, 50, 3, today.AddDays(14));

        var serbianToday = new ScratchCalendar(DayOfWeek.Monday).DateOf(DateTime.UtcNow);
        TodaysReward = new ScratchReward(
            ProductSeed.TourOfAForgottenOwner.OwnerId, ProductSeed.TourOfAForgottenOwner.Id, 25, 10, serbianToday);
        TodaysReward.Give(serbianToday);
    }

    public static ScratchReward[] All => [UpcomingReward, StartedReward, AnotherOwnersReward, TodaysReward];
}
