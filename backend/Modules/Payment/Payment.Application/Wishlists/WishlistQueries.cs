using Payment.Application.ShoppingCarts;

namespace Payment.Application.Wishlists;

public sealed class WishlistQueries
{
    private readonly IWishlistReadRepository _wishlistReadRepository;
    private readonly IShoppingCartReadRepository _cartReadRepository;

    public WishlistQueries(
        IWishlistReadRepository wishlistReadRepository,
        IShoppingCartReadRepository cartReadRepository)
    {
        _wishlistReadRepository = wishlistReadRepository;
        _cartReadRepository = cartReadRepository;
    }

    public async Task<List<WishlistItemDto>> GetWishlistAsync(Guid ownerId)
    {
        var items = await _wishlistReadRepository.GetOpenItemsAsync(ownerId);
        var inCart = await _cartReadRepository.GetItemReferencesAsync(ownerId);

        return items
            .Select(item => item with
            {
                InCart = inCart.Any(reference =>
                    reference.Type == item.Type && reference.EntityId == item.EntityId)
            })
            .ToList();
    }
}
