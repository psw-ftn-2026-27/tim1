using Payment.Domain.Products;
using Shared.Domain;

namespace Payment.Domain.Wishlists;

public sealed class WishlistItem : Entity
{
    public ProductReference Reference { get; private set; }
    public DateTime AddedAt { get; private set; }

    public decimal PriceAtAddition { get; private set; }

    public DateTime? RemovedAt { get; private set; }

    public WishlistRemovalReason? RemovalReason { get; private set; }

    private WishlistItem()
    {
        Reference = null!;
    }

    public WishlistItem(ProductReference reference, decimal priceAtAddition) : base(Guid.NewGuid())
    {
        Reference = reference;
        AddedAt = DateTime.UtcNow;
        PriceAtAddition = priceAtAddition;
    }

    internal void Close(WishlistRemovalReason reason)
    {
        RemovedAt = DateTime.UtcNow;
        RemovalReason = reason;
    }
}
