using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.ShoppingCarts;

public class ShoppingCartTests
{
    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000001"));

    private static readonly ProductReference MountainRide =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000002"));

    private static ShoppingCart CreateCartWithTheFortressTour()
    {
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(FortressTour);
        return cart;
    }

    private static ShoppingCart CreateCartWithBothTours()
    {
        var cart = CreateCartWithTheFortressTour();
        cart.AddItem(MountainRide);
        return cart;
    }

    [Fact]
    public void Product_already_in_the_cart_is_not_added_a_second_time()
    {
        var cart = CreateCartWithBothTours();

        var adding = () => cart.AddItem(FortressTour);

        adding.Should().Throw<DomainException>();
        cart.Items.Should().HaveCount(2);
    }

    [Fact]
    public void Added_product_joins_the_items_of_the_cart()
    {
        var cart = CreateCartWithTheFortressTour();

        cart.AddItem(MountainRide);

        cart.Items.Select(item => item.Reference).Should().BeEquivalentTo([FortressTour, MountainRide]);
    }

    [Fact]
    public void Removed_item_leaves_the_cart()
    {
        var cart = CreateCartWithBothTours();

        cart.RemoveItem(MountainRide);

        cart.Items.Should().ContainSingle(item => item.Reference == FortressTour);
    }

    [Fact]
    public void Item_the_cart_does_not_hold_cannot_be_removed()
    {
        var cart = CreateCartWithTheFortressTour();

        var removing = () => cart.RemoveItem(MountainRide);

        removing.Should().Throw<DomainException>();
        cart.Items.Should().ContainSingle(item => item.Reference == FortressTour);
    }

    [Fact]
    public void Paid_cart_forgets_its_coupon()
    {
        var cart = CreateCartWithTheFortressTour();
        cart.ApplyCoupon(new Coupon(WellKnownUsers.SecondExplorer, null, 10, DateTime.UtcNow.AddDays(1)));

        cart.Clear();

        cart.CouponCode.Should().BeNull();
    }
}
