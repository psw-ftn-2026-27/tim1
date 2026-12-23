using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Wishlists;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Purchases;

public class WishlistAdditionTests
{
    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("70000000-0000-0000-0000-000000000001"));

    [Fact]
    public void Tour_the_tourist_already_bought_does_not_join_their_wishlist()
    {
        var wishlist = new Wishlist(WellKnownUsers.Explorer);
        var tour = new Product(FortressTour, "Walk around the Petrovaradin fortress", 1200m, WellKnownUsers.SecondExplorer);
        var owned = new Purchase(WellKnownUsers.Explorer, FortressTour, 1200m);

        var adding = () => new WishlistAddition().Add(wishlist, tour, [owned]);

        adding.Should().Throw<DomainException>();
        wishlist.Items.Should().BeEmpty();
    }
}
