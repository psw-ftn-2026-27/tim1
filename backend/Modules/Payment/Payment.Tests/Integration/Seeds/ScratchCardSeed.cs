using Payment.Domain.Coupons;
using Payment.Domain.ScratchCards;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

/// <summary>The scratched cards and the coupons made for one recipient, as a scratch makes them.</summary>
internal static class ScratchCardSeed
{
    /// <summary>The coupon of the card the second explorer scratched today, already spent.</summary>
    public static readonly Coupon SecondExplorersUsedCoupon;

    /// <summary>Today's card of the second explorer, holding the given piece of today's reward.</summary>
    public static readonly ScratchCard SecondExplorersCard;

    /// <summary>A valid coupon of the forgotten owner's tour that only another user may spend.</summary>
    public static readonly Coupon AnotherUsersCoupon = new(
        ProductSeed.TourOfAForgottenOwner.OwnerId,
        ProductSeed.TourOfAForgottenOwner.Id,
        25,
        DateTime.UtcNow.AddDays(3),
        WellKnownUsers.Explorer);

    /// <summary>A user who already bought the tour, without spending the coupon they scratched for it.</summary>
    public static readonly Guid OwnedTourUser = WishlistSeed.WishlistBuyersWishlist.OwnerId;

    public static readonly Coupon OwnedTourCoupon = new(
        ProductSeed.TourOfAForgottenOwner.OwnerId,
        ProductSeed.TourOfAForgottenOwner.Id,
        30,
        DateTime.UtcNow.AddDays(3),
        OwnedTourUser);

    /// <summary>Holds the last piece of today's reward, which no scratch of a test reaches.</summary>
    public static readonly ScratchCard OwnedTourCard = new(
        OwnedTourUser,
        ScratchRewardSeed.TodaysReward.ScratchDate,
        ScratchRewardSeed.TodaysReward.Id,
        OwnedTourCoupon.Id,
        ScratchRewardSeed.TodaysReward.Quantity,
        DateTime.UtcNow);

    /// <summary>
    /// An expired coupon of the forgotten owner's tour. A coupon cannot be made already expired,
    /// so it expires a millisecond after it is made, which is over before any request is sent.
    /// </summary>
    public static readonly Coupon ExpiredCoupon = new(
        ProductSeed.TourOfAForgottenOwner.OwnerId,
        ProductSeed.TourOfAForgottenOwner.Id,
        25,
        DateTime.UtcNow.AddMilliseconds(1));

    static ScratchCardSeed()
    {
        SecondExplorersUsedCoupon = new Coupon(
            ProductSeed.TourOfAForgottenOwner.OwnerId,
            ProductSeed.TourOfAForgottenOwner.Id,
            25,
            DateTime.UtcNow.AddDays(3),
            DemoUsers.SecondExplorer);
        SecondExplorersUsedCoupon.Use(DateTime.UtcNow);

        SecondExplorersCard = new ScratchCard(
            DemoUsers.SecondExplorer,
            ScratchRewardSeed.TodaysReward.ScratchDate,
            ScratchRewardSeed.TodaysReward.Id,
            SecondExplorersUsedCoupon.Id,
            1,
            DateTime.UtcNow);
    }

    public static object[] All =>
    [
        SecondExplorersUsedCoupon, SecondExplorersCard, AnotherUsersCoupon,
        OwnedTourCoupon, OwnedTourCard, ExpiredCoupon
    ];
}
