using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.ScratchCards;
using Payment.Domain.Coupons;
using Payment.Domain.ScratchRewards;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.ScratchCards;

public class ScratchCardsQueryTests : BaseIntegrationTest
{
    public ScratchCardsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Todays_card_is_shown_with_its_coupon_after_the_coupon_is_used()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");

        var card = await client.GetFromJsonAsync<ScratchCardDto>("/api/payment/scratch-cards/today", JsonOptions);

        card!.Coupon!.Status.Should().Be(CouponStatus.Used);
        card.Coupon.Code.Should().Be(ScratchCardSeed.SecondExplorersUsedCoupon.Code);
        card.Coupon.TourId.Should().Be(ProductSeed.TourOfAForgottenOwner.Reference.EntityId);
    }

    [Fact]
    public async Task Coupon_for_a_tour_the_user_already_bought_is_marked_as_owned()
    {
        var client = Factory.CreateClientFor(ScratchCardSeed.OwnedTourUser, "explorer");

        var card = await client.GetFromJsonAsync<ScratchCardDto>("/api/payment/scratch-cards/today", JsonOptions);

        card!.Coupon!.TourOwned.Should().BeTrue();
    }

    [Fact]
    public async Task Untouched_card_tells_the_discount_and_the_expiry_of_the_coupon()
    {
        var client = Factory.CreateClientFor(DemoUsers.ThirdExplorer, "explorer");
        var reward = ScratchRewardSeed.TodaysReward;
        var expiry = new ScratchCalendar(DayOfWeek.Monday).CouponExpiry(reward.ScratchDate);

        var card = await client.GetFromJsonAsync<ScratchCardDto>("/api/payment/scratch-cards/today", JsonOptions);

        card!.MaxPercent.Should().Be(reward.Percent);
        card.SamePercent.Should().BeTrue();
        card.CouponExpiresAt.Should().Be(expiry);
    }

    [Fact]
    public async Task Untouched_card_does_not_reveal_the_tours()
    {
        var client = Factory.CreateClientFor(DemoUsers.ThirdExplorer, "explorer");

        var body = await client.GetStringAsync("/api/payment/scratch-cards/today");

        body.Should().NotContain(ProductSeed.TourOfAForgottenOwner.Name);
    }

    [Fact]
    public async Task Owner_of_the_only_rewarded_tour_is_offered_nothing()
    {
        var client = Factory.CreateClientFor(ProductSeed.TourOfAForgottenOwner.OwnerId, "explorer");

        var card = await client.GetFromJsonAsync<ScratchCardDto>("/api/payment/scratch-cards/today", JsonOptions);

        card!.MaxPercent.Should().BeNull();
    }

    [Fact]
    public async Task Venue_owner_cannot_see_the_scratch_card()
    {
        var client = Factory.CreateClientFor(DemoUsers.ThirdExplorer, "venue");

        var response = await client.GetAsync("/api/payment/scratch-cards/today");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
