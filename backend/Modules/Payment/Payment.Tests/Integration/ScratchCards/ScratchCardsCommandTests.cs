using System.Net;
using FluentAssertions;
using Payment.Domain.ScratchRewards;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.ScratchCards;

public class ScratchCardsCommandTests : BaseIntegrationTest
{
    private const string Route = "/api/payment/scratch-cards/today";

    public ScratchCardsCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Scratched_card_takes_a_piece_and_makes_a_coupon_for_the_user()
    {
        var client = Factory.CreateClientFor(DemoUsers.ThirdExplorer, "explorer");
        var reward = ScratchRewardSeed.TodaysReward;
        var expiry = new ScratchCalendar(DayOfWeek.Monday).CouponExpiry(reward.ScratchDate);

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var card = assertContext.ScratchCards.Single(stored => stored.UserId == DemoUsers.ThirdExplorer);
        card.ScratchDate.Should().Be(reward.ScratchDate);
        card.RewardId.Should().Be(reward.Id);
        card.PieceNumber.Should().Be(reward.GivenCount + 1);
        assertContext.ScratchRewards.Single(stored => stored.Id == reward.Id)
            .GivenCount.Should().Be(reward.GivenCount + 1);
        var coupon = assertContext.Coupons.Single(stored => stored.Id == card.CouponId);
        coupon.RecipientId.Should().Be(DemoUsers.ThirdExplorer);
        coupon.ProductId.Should().Be(reward.ProductId);
        coupon.Percent.Should().Be(reward.Percent);
        coupon.ExpiresAt.Should().Be(expiry);
    }

    [Fact]
    public async Task Repeated_scratch_on_the_same_day_changes_nothing()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var cardCountBefore = arrangeContext.ScratchCards.Count();
        var couponCountBefore = arrangeContext.Coupons.Count();

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchCards.Count().Should().Be(cardCountBefore);
        assertContext.Coupons.Count().Should().Be(couponCountBefore);
        assertContext.ScratchRewards.Single(stored => stored.Id == ScratchRewardSeed.TodaysReward.Id)
            .GivenCount.Should().Be(ScratchRewardSeed.TodaysReward.GivenCount);
    }

    [Fact]
    public async Task Scratch_without_a_reward_for_the_user_records_nothing()
    {
        var client = Factory.CreateClientFor(ScratchRewardSeed.TodaysReward.OwnerId, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var cardCountBefore = arrangeContext.ScratchCards.Count();
        var couponCountBefore = arrangeContext.Coupons.Count();

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchCards.Count().Should().Be(cardCountBefore);
        assertContext.Coupons.Count().Should().Be(couponCountBefore);
        assertContext.ScratchRewards.Single(stored => stored.Id == ScratchRewardSeed.TodaysReward.Id)
            .GivenCount.Should().Be(ScratchRewardSeed.TodaysReward.GivenCount);
    }

    [Fact]
    public async Task User_with_an_unconfirmed_email_cannot_scratch()
    {
        var client = Factory.CreateClientWithUnconfirmedEmailFor(DemoUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_scratch()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Venue_owner_cannot_scratch()
    {
        var client = Factory.CreateClientFor(DemoUsers.ThirdExplorer, "venue");

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_cannot_scratch()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
