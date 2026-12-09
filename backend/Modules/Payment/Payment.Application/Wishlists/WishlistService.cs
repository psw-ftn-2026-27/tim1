using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Wishlists;
using Shared.Domain.Exceptions;

namespace Payment.Application.Wishlists;

public sealed class WishlistService
{
    private readonly IWishlistRepository _wishlistRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly WishlistAddition _wishlistAddition;
    private readonly IUnitOfWork _unitOfWork;

    public WishlistService(
        IWishlistRepository wishlistRepository,
        IProductRepository productRepository,
        IPurchaseRepository purchaseRepository,
        WishlistAddition wishlistAddition,
        IUnitOfWork unitOfWork)
    {
        _wishlistRepository = wishlistRepository;
        _productRepository = productRepository;
        _purchaseRepository = purchaseRepository;
        _wishlistAddition = wishlistAddition;
        _unitOfWork = unitOfWork;
    }

    public async Task AddItemAsync(Guid ownerId, ProductReferenceDto dto)
    {
        var reference = new ProductReference(dto.Type, dto.EntityId);
        var product = await _productRepository.GetByReferenceAsync(reference);
        if (product is null)
        {
            throw new NotFoundException($"Product {dto.Type} {dto.EntityId} is not registered.");
        }

        var wishlist = await _wishlistRepository.GetByOwnerAsync(ownerId);
        if (wishlist is null)
        {
            wishlist = new Wishlist(ownerId);
            _wishlistRepository.Add(wishlist);
        }

        var ownedPurchases = await _purchaseRepository.GetOfBuyerAsync(ownerId, [reference]);

        _wishlistAddition.Add(wishlist, product, ownedPurchases);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveItemAsync(Guid ownerId, ProductReferenceDto dto)
    {
        var wishlist = await _wishlistRepository.GetByOwnerAsync(ownerId);
        if (wishlist is null)
        {
            throw new NotFoundException($"Wishlist of owner {ownerId} does not exist.");
        }

        wishlist.Remove(new ProductReference(dto.Type, dto.EntityId));
        await _unitOfWork.SaveChangesAsync();
    }
}
