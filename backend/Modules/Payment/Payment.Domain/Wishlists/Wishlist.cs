using Payment.Domain.Products;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Wishlists;

public sealed class Wishlist : AggregateRoot
{
    private readonly List<WishlistItem> _items = [];

    public Guid OwnerId { get; private set; }

    public IReadOnlyList<WishlistItem> Items => _items;

    private Wishlist() { }

    public Wishlist(Guid ownerId) : base(Guid.NewGuid())
    {
        OwnerId = ownerId;
    }

    public void Add(ProductReference reference, decimal currentPrice)
    {
        if (OpenItemOf(reference) is not null)
        {
            throw new DomainException("The tour is already on the wishlist.");
        }

        _items.Add(new WishlistItem(reference, currentPrice));
    }

    public void Remove(ProductReference reference)
    {
        var item = OpenItemOf(reference);
        if (item is null)
        {
            throw new DomainException("The tour is not on the wishlist.");
        }

        item.Close(WishlistRemovalReason.RemovedByTourist);
    }

    public void MarkPurchased(IReadOnlyList<ProductReference> references)
    {
        foreach (var reference in references)
        {
            OpenItemOf(reference)?.Close(WishlistRemovalReason.Purchased);
        }
    }

    private WishlistItem? OpenItemOf(ProductReference reference)
    {
        return _items.FirstOrDefault(item => item.RemovedAt is null && item.Reference == reference);
    }
}
