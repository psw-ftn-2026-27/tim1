using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Wishlists;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Wishlists;

public class WishlistQueryTests : BaseIntegrationTest
{
    public WishlistQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Wishlist_shows_only_the_open_items_of_the_tourist_newest_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var openItems = WishlistSeed.ExplorersWishlist.Items.Where(item => item.RemovedAt == null).ToList();

        var items = await client.GetFromJsonAsync<List<WishlistItemDto>>("/api/payment/wishlist", JsonOptions);

        items!.Select(item => item.EntityId).Should().BeEquivalentTo(
            openItems.Select(item => item.Reference.EntityId));
        items.Should().BeInDescendingOrder(item => item.AddedAt);
        var fortressTour = items.Single(item => item.EntityId == ProductSeed.DemoExplorersTour.Reference.EntityId);
        fortressTour.Name.Should().Be(ProductSeed.DemoExplorersTour.Name);
        fortressTour.CurrentPrice.Should().Be(ProductSeed.DemoExplorersTour.Price);
        fortressTour.PriceAtAddition.Should().Be(openItems
            .Single(item => item.Reference == ProductSeed.DemoExplorersTour.Reference).PriceAtAddition);
    }
}
