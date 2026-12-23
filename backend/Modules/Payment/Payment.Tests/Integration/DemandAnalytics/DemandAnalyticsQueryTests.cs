using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.DemandAnalytics;
using Payment.Domain.Wishlists;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.DemandAnalytics;

public class DemandAnalyticsQueryTests : BaseIntegrationTest
{
    public DemandAnalyticsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData("20000000-0000-0000-0000-000000000001")]
    [InlineData("90000000-0000-0000-0000-000000000001")]
    public async Task Author_sees_the_demand_for_their_own_tours_only(string author)
    {
        var authorId = Guid.Parse(author);
        var client = Factory.CreateClientFor(authorId, "explorer");

        var tours = await client.GetFromJsonAsync<List<TourDemandDto>>("/api/payment/analytics", JsonOptions);

        tours!.Select(tour => tour.TourId).Should().BeEquivalentTo(ProductSeed.All
            .Where(product => product.OwnerId == authorId)
            .Select(product => product.Reference.EntityId));
    }

    [Fact]
    public async Task Tourist_who_added_a_tour_again_counts_once_and_only_a_purchase_from_the_list_counts_as_bought_from_it()
    {
        var tour = ProductSeed.TourOfAForgottenOwner;
        var client = Factory.CreateClientFor(tour.OwnerId, "explorer");
        var itemsOfTheTour = WishlistSeed.All
            .Select(wishlist => wishlist.Items.Where(item => item.Reference == tour.Reference).ToList())
            .Where(items => items.Count > 0)
            .ToList();

        var tours = await client.GetFromJsonAsync<List<TourDemandDto>>("/api/payment/analytics", JsonOptions);

        var demand = tours!.Single(row => row.TourId == tour.Reference.EntityId);
        demand.EverAdded.Should().Be(itemsOfTheTour.Count);
        demand.Waiting.Should().Be(itemsOfTheTour.Count(items => items.Any(item => item.RemovedAt == null)));
        demand.PurchasedFromWishlist.Should().Be(itemsOfTheTour.Count(items =>
            items.Any(item => item.RemovalReason == WishlistRemovalReason.Purchased)));
    }

    [Fact]
    public async Task Chart_covers_thirty_days_with_todays_purchases_on_the_last_day_and_none_on_the_others()
    {
        var tour = ProductSeed.TourOfAForgottenOwner;
        var client = Factory.CreateClientFor(tour.OwnerId, "explorer");

        var details = await client.GetFromJsonAsync<TourDemandDetailsDto>(
            $"/api/payment/analytics/{tour.Reference.EntityId}", JsonOptions);

        var days = details!.DailyPurchases;
        days.Should().HaveCount(30);
        days[^1].Day.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow));
        days[^1].Purchases.Should().Be(PurchaseSeed.All.Count(purchase => purchase.Reference == tour.Reference));
        days.SkipLast(1).Should().OnlyContain(day => day.Purchases == 0);
    }

    [Fact]
    public async Task Author_cannot_see_the_demand_for_a_tour_of_another_author()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.GetAsync(
            $"/api/payment/analytics/{ProductSeed.TourOfAForgottenOwner.Reference.EntityId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_demand_for_tours()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/analytics");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_the_demand_for_tours()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/payment/analytics");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
