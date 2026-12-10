using Payment.Domain.Products;

namespace Payment.Domain.ShoppingCarts;

/// <summary>
/// One product a customer has put in their cart. The item names the product and nothing else:
/// what it costs is read from the product and the promotion of the moment, so a cart never
/// shows a price that is no longer offered.
/// </summary>
public sealed record OrderItem
{
    public ProductReference Reference { get; private init; }

    private OrderItem()
    {
        Reference = null!;
    }

    public OrderItem(ProductReference reference)
    {
        Reference = reference;
    }
}
