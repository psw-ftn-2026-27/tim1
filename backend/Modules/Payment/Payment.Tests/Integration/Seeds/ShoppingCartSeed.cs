using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

/// <summary>
/// Every item builds a <see cref="ProductReference"/> of its own instead of reusing the one the
/// product seed holds: a reference is an owned value, and one instance belongs to one owner.
/// An item carries no price, so what a cart comes to follows the products and the promotions.
/// </summary>
internal static class ShoppingCartSeed
{
    /// <summary>Holds both tours.</summary>
    public static readonly ShoppingCart ExplorersCart;

    /// <summary>Holds the tour of a forgotten owner alone.</summary>
    public static readonly ShoppingCart SecondExplorersCart;

    /// <summary>
    /// Holds both tours, for a customer who owns neither of them and whose wallet covers the
    /// whole cart.
    /// </summary>
    public static readonly ShoppingCart BuyersCart;

    /// <summary>Holds a tour no product stands for any more.</summary>
    public static readonly ShoppingCart CartWithAnUnregisteredProduct;

    /// <summary>Holds the demo tour and remembers a valid coupon for it.</summary>
    public static readonly ShoppingCart CartWithACoupon;

    /// <summary>Remembers a coupon that has expired since it was applied.</summary>
    public static readonly ShoppingCart CartWithAnExpiredCoupon;

    /// <summary>Remembers a coupon that has been spent since it was applied.</summary>
    public static readonly ShoppingCart CartWithAUsedCoupon;

    /// <summary>Remembers a coupon of the demo tour, which is no longer in the cart.</summary>
    public static readonly ShoppingCart CartWithoutTheTourOfItsCoupon;

    static ShoppingCartSeed()
    {
        ExplorersCart = new ShoppingCart(WellKnownUsers.Explorer);
        ExplorersCart.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId));
        ExplorersCart.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId));

        SecondExplorersCart = new ShoppingCart(WellKnownUsers.SecondExplorer);
        SecondExplorersCart.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId));

        BuyersCart = new ShoppingCart(DemoUsers.SecondExplorer);
        BuyersCart.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId));
        BuyersCart.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId));

        CartWithAnUnregisteredProduct = new ShoppingCart(DemoUsers.Explorer);
        CartWithAnUnregisteredProduct.AddItem(
            new ProductReference(ProductType.Tour, Guid.Parse("30000000-0000-0000-0000-000000000009")));

        CartWithACoupon = new ShoppingCart(Guid.Parse("a0000000-0000-0000-0000-000000000001"));
        CartWithACoupon.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId));
        CartWithACoupon.ApplyCoupon(CouponSeed.DemoExplorersTourCoupon);

        CartWithAnExpiredCoupon = new ShoppingCart(Guid.Parse("a0000000-0000-0000-0000-000000000002"));
        CartWithAnExpiredCoupon.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId));
        CartWithAnExpiredCoupon.ApplyCoupon(ScratchCardSeed.ExpiredCoupon);

        CartWithAUsedCoupon = new ShoppingCart(Guid.Parse("a0000000-0000-0000-0000-000000000003"));
        CartWithAUsedCoupon.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId));
        CartWithAUsedCoupon.ApplyCoupon(CouponSeed.ForgottenOwnersUsedCoupon);

        CartWithoutTheTourOfItsCoupon = new ShoppingCart(Guid.Parse("a0000000-0000-0000-0000-000000000004"));
        CartWithoutTheTourOfItsCoupon.AddItem(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId));
        CartWithoutTheTourOfItsCoupon.ApplyCoupon(CouponSeed.DemoExplorersTourCoupon);
    }

    public static ShoppingCart[] All =>
        [
            ExplorersCart, SecondExplorersCart, BuyersCart, CartWithAnUnregisteredProduct,
            CartWithACoupon, CartWithAnExpiredCoupon, CartWithAUsedCoupon, CartWithoutTheTourOfItsCoupon
        ];
}
