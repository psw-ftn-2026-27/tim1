using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.ScratchRewards;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.ScratchRewards;

public class ScratchRewardsCommandTests : BaseIntegrationTest
{
    private const string Route = "/api/payment/scratch-rewards";

    public ScratchRewardsCommandTests(PaymentApiFactory factory) : base(factory) { }

    private static string WithdrawRoute(Guid rewardId) => $"{Route}/{rewardId}/withdraw";

    [Fact]
    public async Task Offered_reward_is_recorded_for_the_coming_scratch_day_with_nothing_given()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var dto = new OfferRewardDto(ProductSeed.DemoExplorersTour.Id, 35, 7);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.ScratchRewards.Count();

        var response = await client.PostAsJsonAsync(Route, dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchRewards.Count().Should().Be(countBefore + 1);
        var stored = assertContext.ScratchRewards.Single(reward => reward.Percent == 35);
        stored.OwnerId.Should().Be(DemoUsers.Explorer);
        stored.ProductId.Should().Be(ProductSeed.DemoExplorersTour.Id);
        stored.Quantity.Should().Be(7);
        // The scratch day of the tests is today, so the coming one is a week ahead.
        stored.ScratchDate.DayOfWeek.Should().Be(ScratchRewardSeed.TodaysReward.ScratchDate.DayOfWeek);
        stored.ScratchDate.Should().BeAfter(today).And.BeOnOrBefore(today.AddDays(8));
        stored.GivenCount.Should().Be(0);
        stored.WithdrawnOn.Should().BeNull();
    }

    [Fact]
    public async Task Reward_over_a_product_that_is_not_registered_finds_no_product()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var dto = new OfferRewardDto(Guid.Parse("70000000-0000-0000-0000-000000000009"), 35, 7);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.ScratchRewards.Count();

        var response = await client.PostAsJsonAsync(Route, dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchRewards.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Reward_on_a_free_tour_is_not_recorded()
    {
        var client = Factory.CreateClientFor(ProductSeed.FreeTour.OwnerId, "explorer");
        var dto = new OfferRewardDto(ProductSeed.FreeTour.Id, 35, 7);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.ScratchRewards.Count();

        var response = await client.PostAsJsonAsync(Route, dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchRewards.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Owner_withdraws_their_upcoming_reward()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.PostAsync(WithdrawRoute(ScratchRewardSeed.UpcomingReward.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchRewards.Single(reward => reward.Id == ScratchRewardSeed.UpcomingReward.Id)
            .WithdrawnOn.Should().NotBeNull();
    }

    [Fact]
    public async Task Reward_of_another_owner_is_not_withdrawn()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.PostAsync(WithdrawRoute(ScratchRewardSeed.AnotherOwnersReward.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchRewards.Single(reward => reward.Id == ScratchRewardSeed.AnotherOwnersReward.Id)
            .WithdrawnOn.Should().BeNull();
    }

    [Fact]
    public async Task Reward_whose_day_has_started_is_not_withdrawn()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.PostAsync(WithdrawRoute(ScratchRewardSeed.StartedReward.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ScratchRewards.Single(reward => reward.Id == ScratchRewardSeed.StartedReward.Id)
            .WithdrawnOn.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_offer_a_reward()
    {
        var client = Factory.CreateClient();
        var dto = new OfferRewardDto(ProductSeed.DemoExplorersTour.Id, 35, 7);

        var response = await client.PostAsJsonAsync(Route, dto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_offer_a_reward()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var dto = new OfferRewardDto(ProductSeed.DemoExplorersTour.Id, 35, 7);

        var response = await client.PostAsJsonAsync(Route, dto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_withdraw_a_reward()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(WithdrawRoute(ScratchRewardSeed.UpcomingReward.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_withdraw_a_reward()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(WithdrawRoute(ScratchRewardSeed.UpcomingReward.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
