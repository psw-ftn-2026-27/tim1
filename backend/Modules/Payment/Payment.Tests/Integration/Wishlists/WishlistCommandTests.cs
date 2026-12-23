using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Products;
using Payment.Domain.Products;
using Payment.Domain.Wishlists;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Wishlists;

public class WishlistCommandTests : BaseIntegrationTest
{
    public WishlistCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_adds_a_tour_and_their_wishlist_holds_an_open_item_with_the_price_of_the_product()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = new ProductReferenceDto(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId);

        var response = await client.PostAsJsonAsync("/api/payment/wishlist/items", tour);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedWishlist = assertContext.Wishlists.Single(wishlist =>
            wishlist.Id == WishlistSeed.SecondExplorersWishlist.Id);
        storedWishlist.Items.Should().HaveCount(WishlistSeed.SecondExplorersWishlist.Items.Count + 1);
        storedWishlist.Items.Should().ContainSingle(item =>
            item.Reference == ProductSeed.DemoExplorersTour.Reference
            && item.RemovedAt == null
            && item.PriceAtAddition == ProductSeed.DemoExplorersTour.Price);
    }

    [Fact]
    public async Task Tourist_cannot_add_a_tour_they_already_bought()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = new ProductReferenceDto(ProductType.Tour, PurchaseSeed.SecondExplorersRide.Reference.EntityId);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var itemCountBefore = arrangeContext.Wishlists
            .Single(wishlist => wishlist.Id == WishlistSeed.SecondExplorersWishlist.Id).Items.Count;

        var response = await client.PostAsJsonAsync("/api/payment/wishlist/items", tour);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wishlists
            .Single(wishlist => wishlist.Id == WishlistSeed.SecondExplorersWishlist.Id)
            .Items.Count.Should().Be(itemCountBefore);
    }

    [Fact]
    public async Task Tourist_cannot_add_a_tour_that_does_not_exist()
    {
        var newTourist = Guid.NewGuid();
        var client = Factory.CreateClientFor(newTourist, "explorer");
        var tour = new ProductReferenceDto(ProductType.Tour, Guid.Parse("30000000-0000-0000-0000-000000000009"));
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var wishlistCountBefore = arrangeContext.Wishlists.Count();

        var response = await client.PostAsJsonAsync("/api/payment/wishlist/items", tour);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wishlists.Count().Should().Be(wishlistCountBefore);
        assertContext.Wishlists.Should().NotContain(wishlist => wishlist.OwnerId == newTourist);
    }

    [Fact]
    public async Task Tourist_removes_a_tour_and_its_item_is_closed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var removedTour = ProductSeed.TourOfAForgottenOwner.Reference;
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var itemCountBefore = arrangeContext.Wishlists
            .Single(wishlist => wishlist.Id == WishlistSeed.ExplorersWishlist.Id).Items.Count;

        var response = await client.DeleteAsync(
            $"/api/payment/wishlist/items/{removedTour.EntityType}/{removedTour.EntityId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedWishlist = assertContext.Wishlists.Single(wishlist =>
            wishlist.Id == WishlistSeed.ExplorersWishlist.Id);
        storedWishlist.Items.Should().HaveCount(itemCountBefore);
        var item = storedWishlist.Items.Single(storedItem => storedItem.Reference == removedTour);
        item.RemovedAt.Should().NotBeNull();
        item.RemovalReason.Should().Be(WishlistRemovalReason.RemovedByTourist);
    }

    [Fact]
    public async Task Tourist_cannot_remove_a_tour_that_is_not_on_their_wishlist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = ProductSeed.DemoExplorersTour.Reference;
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var closedItemsBefore = arrangeContext.Wishlists
            .Single(wishlist => wishlist.Id == WishlistSeed.SecondExplorersWishlist.Id)
            .Items.Select(item => new { item.Id, item.RemovedAt, item.RemovalReason })
            .ToList();

        var response = await client.DeleteAsync(
            $"/api/payment/wishlist/items/{tour.EntityType}/{tour.EntityId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wishlists
            .Single(wishlist => wishlist.Id == WishlistSeed.SecondExplorersWishlist.Id)
            .Items.Select(item => new { item.Id, item.RemovedAt, item.RemovalReason })
            .Should().BeEquivalentTo(closedItemsBefore);
    }

    [Fact]
    public async Task Tourist_without_a_wishlist_cannot_remove_a_tour()
    {
        var newTourist = Guid.NewGuid();
        var client = Factory.CreateClientFor(newTourist, "explorer");
        var tour = ProductSeed.DemoExplorersTour.Reference;

        var response = await client.DeleteAsync(
            $"/api/payment/wishlist/items/{tour.EntityType}/{tour.EntityId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wishlists.Should().NotContain(wishlist => wishlist.OwnerId == newTourist);
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_a_tour_to_a_wishlist()
    {
        var client = Factory.CreateClient();
        var tour = new ProductReferenceDto(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId);

        var response = await client.PostAsJsonAsync("/api/payment/wishlist/items", tour);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_a_tour_to_a_wishlist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var tour = new ProductReferenceDto(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId);

        var response = await client.PostAsJsonAsync("/api/payment/wishlist/items", tour);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_tour_from_a_wishlist()
    {
        var client = Factory.CreateClient();
        var removedTour = ProductSeed.TourOfAForgottenOwner.Reference;

        var response = await client.DeleteAsync(
            $"/api/payment/wishlist/items/{removedTour.EntityType}/{removedTour.EntityId}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_tour_from_a_wishlist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var removedTour = ProductSeed.TourOfAForgottenOwner.Reference;

        var response = await client.DeleteAsync(
            $"/api/payment/wishlist/items/{removedTour.EntityType}/{removedTour.EntityId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
