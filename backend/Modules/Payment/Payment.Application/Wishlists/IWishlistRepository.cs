using Payment.Domain.Wishlists;

namespace Payment.Application.Wishlists;

public interface IWishlistRepository
{
    Task<Wishlist?> GetByOwnerAsync(Guid ownerId);
    void Add(Wishlist wishlist);
}
