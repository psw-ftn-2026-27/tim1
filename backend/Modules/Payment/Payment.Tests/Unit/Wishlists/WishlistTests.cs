using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Wishlists;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Wishlists;

public class WishlistTests
{
    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("60000000-0000-0000-0000-000000000001"));

    private static readonly ProductReference MountainRide =
        new(ProductType.Tour, Guid.Parse("60000000-0000-0000-0000-000000000002"));

    private static Wishlist CreateWishlistWithTheFortressTour()
    {
        var wishlist = new Wishlist(WellKnownUsers.Explorer);
        wishlist.Add(FortressTour, 1200m);
        return wishlist;
    }

    [Fact]
    public void Added_tour_keeps_the_price_it_had_when_it_was_added()
    {
        var wishlist = new Wishlist(WellKnownUsers.Explorer);

        wishlist.Add(FortressTour, 1200m);

        var item = wishlist.Items.Should().ContainSingle().Subject;
        item.Reference.Should().Be(FortressTour);
        item.PriceAtAddition.Should().Be(1200m);
        item.AddedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        item.RemovedAt.Should().BeNull();
    }

    [Fact]
    public void Tour_already_on_the_wishlist_is_not_added_a_second_time()
    {
        var wishlist = CreateWishlistWithTheFortressTour();

        var adding = () => wishlist.Add(FortressTour, 1000m);

        adding.Should().Throw<DomainException>();
        wishlist.Items.Should().ContainSingle(item => item.PriceAtAddition == 1200m);
    }

    [Fact]
    public void Tour_added_again_after_removal_opens_a_new_item_and_the_old_one_stays_closed()
    {
        var wishlist = CreateWishlistWithTheFortressTour();
        wishlist.Remove(FortressTour);

        wishlist.Add(FortressTour, 1000m);

        wishlist.Items.Should().HaveCount(2);
        wishlist.Items.Should().ContainSingle(item =>
            item.RemovedAt != null && item.RemovalReason == WishlistRemovalReason.RemovedByTourist);
        wishlist.Items.Should().ContainSingle(item =>
            item.RemovedAt == null && item.RemovalReason == null && item.PriceAtAddition == 1000m);
    }

    [Fact]
    public void Removed_tour_stays_as_a_closed_item_removed_by_the_tourist()
    {
        var wishlist = CreateWishlistWithTheFortressTour();

        wishlist.Remove(FortressTour);

        var item = wishlist.Items.Should().ContainSingle().Subject;
        item.RemovedAt.Should().NotBeNull();
        item.RemovalReason.Should().Be(WishlistRemovalReason.RemovedByTourist);
        item.PriceAtAddition.Should().Be(1200m);
    }

    [Fact]
    public void Tour_that_is_not_on_the_wishlist_cannot_be_removed()
    {
        var wishlist = CreateWishlistWithTheFortressTour();

        var removing = () => wishlist.Remove(MountainRide);

        removing.Should().Throw<DomainException>();
        wishlist.Items.Should().ContainSingle(item => item.RemovedAt == null);
    }

    [Fact]
    public void Purchase_closes_the_open_items_of_bought_tours_and_skips_tours_off_the_wishlist()
    {
        var wishlist = CreateWishlistWithTheFortressTour();

        wishlist.MarkPurchased([FortressTour, MountainRide]);

        var item = wishlist.Items.Should().ContainSingle().Subject;
        item.Reference.Should().Be(FortressTour);
        item.RemovedAt.Should().NotBeNull();
        item.RemovalReason.Should().Be(WishlistRemovalReason.Purchased);
    }
}
