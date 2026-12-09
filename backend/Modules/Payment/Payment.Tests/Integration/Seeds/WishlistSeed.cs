using Payment.Domain.Products;
using Payment.Domain.Wishlists;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

/// <summary>
/// Every item builds a <see cref="ProductReference"/> of its own instead of reusing the one the
/// product seed holds: a reference is an owned value, and one instance belongs to one owner.
/// </summary>
internal static class WishlistSeed
{
    /// <summary>
    /// Holds both tours. The fortress tour was removed once and added again while it cost 1500,
    /// so the list also keeps a closed item, and the open one carries more than the tour costs today.
    /// </summary>
    public static readonly Wishlist ExplorersWishlist;

    /// <summary>Holds no tour: the fortress tour was added and then removed by the tourist.</summary>
    public static readonly Wishlist SecondExplorersWishlist;

    /// <summary>
    /// Holds the fortress tour of <see cref="ShoppingCartSeed.BuyersCart"/>, so paying that cart
    /// takes it off the list.
    /// </summary>
    public static readonly Wishlist BuyersWishlist;

    static WishlistSeed()
    {
        ExplorersWishlist = new Wishlist(WellKnownUsers.Explorer);
        ExplorersWishlist.Add(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId),
            1000m);
        ExplorersWishlist.Remove(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId));
        ExplorersWishlist.Add(
            new ProductReference(ProductType.Tour, ProductSeed.TourOfAForgottenOwner.Reference.EntityId),
            ProductSeed.TourOfAForgottenOwner.Price);
        ExplorersWishlist.Add(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId),
            1500m);

        SecondExplorersWishlist = new Wishlist(WellKnownUsers.SecondExplorer);
        SecondExplorersWishlist.Add(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId),
            ProductSeed.DemoExplorersTour.Price);
        SecondExplorersWishlist.Remove(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId));

        BuyersWishlist = new Wishlist(DemoUsers.SecondExplorer);
        BuyersWishlist.Add(
            new ProductReference(ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId),
            ProductSeed.DemoExplorersTour.Price);
    }

    public static Wishlist[] All => [ExplorersWishlist, SecondExplorersWishlist, BuyersWishlist];
}
