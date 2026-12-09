using Payment.Domain.Products;
using Payment.Domain.Wishlists;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Purchases;

/// <summary>
/// Puts a tour on a wishlist, unless its owner already bought it. The wishlist alone cannot
/// tell, because it never sees a purchase, so the rule lives here and not in the application
/// service.
/// </summary>
public sealed class WishlistAddition
{
    public void Add(Wishlist wishlist, Product product, IReadOnlyList<Purchase> ownedPurchases)
    {
        if (ownedPurchases.Any(purchase => purchase.Reference == product.Reference))
        {
            throw new DomainException($"You already own {product.Name}.");
        }

        wishlist.Add(product.Reference, product.Price);
    }
}
