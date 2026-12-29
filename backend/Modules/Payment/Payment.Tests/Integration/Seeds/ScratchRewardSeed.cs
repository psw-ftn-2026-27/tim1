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

    static ScratchRewardSeed()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        UpcomingReward = new ScratchReward(
            DemoUsers.Explorer, ProductSeed.DemoExplorersTour.Id, 20, 10, today.AddDays(14));

        StartedReward = new ScratchReward(
            DemoUsers.Explorer, ProductSeed.DemoExplorersTour.Id, 30, 5, today.AddDays(-7));

        AnotherOwnersReward = new ScratchReward(
            ProductSeed.TourOfAForgottenOwner.OwnerId, ProductSeed.TourOfAForgottenOwner.Id, 50, 3, today.AddDays(14));
    }

    public static ScratchReward[] All => [UpcomingReward, StartedReward, AnotherOwnersReward];
}
