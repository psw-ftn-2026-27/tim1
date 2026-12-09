using Payment.Application.Products;

namespace Payment.Application.Wishlists;

public interface IWishlistReadRepository
{
    Task<List<WishlistItemDto>> GetOpenItemsAsync(Guid ownerId);

    Task<List<ProductReferenceDto>> GetOpenItemReferencesAsync(Guid ownerId);
}
