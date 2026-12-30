using Payment.Application.Coupons;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.ShoppingCarts;

public sealed class ShoppingCartService
{
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly CartAddition _cartAddition;
    private readonly ICouponRepository _couponRepository;
    private readonly ProductOffers _productOffers;
    private readonly CartPricing _cartPricing;
    private readonly IUnitOfWork _unitOfWork;

    public ShoppingCartService(
        IShoppingCartRepository cartRepository,
        IProductRepository productRepository,
        IPurchaseRepository purchaseRepository,
        CartAddition cartAddition,
        ICouponRepository couponRepository,
        ProductOffers productOffers,
        CartPricing cartPricing,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _purchaseRepository = purchaseRepository;
        _cartAddition = cartAddition;
        _couponRepository = couponRepository;
        _productOffers = productOffers;
        _cartPricing = cartPricing;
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

        var cart = await _cartRepository.GetByOwnerAsync(ownerId);
        if (cart is null)
        {
            cart = new ShoppingCart(ownerId);
            _cartRepository.Add(cart);
        }

        var ownedPurchases = await _purchaseRepository.GetOfBuyerAsync(ownerId, [reference]);

        _cartAddition.Add(cart, product, ownedPurchases);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveItemAsync(Guid ownerId, ProductReferenceDto dto)
    {
        var cart = await _cartRepository.GetByOwnerAsync(ownerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of owner {ownerId} does not exist.");
        }

        cart.RemoveItem(new ProductReference(dto.Type, dto.EntityId));
        await _unitOfWork.SaveChangesAsync();
    }

    /// <summary>
    /// Remembers the coupon on the cart. The price is calculated first, only so that the domain
    /// refuses a coupon this customer cannot use on what the cart holds.
    /// </summary>
    public async Task ApplyCouponAsync(Guid ownerId, ApplyCouponDto dto)
    {
        var cart = await _cartRepository.GetByOwnerAsync(ownerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of owner {ownerId} does not exist.");
        }

        var coupon = await _couponRepository.GetByCodeAsync(dto.Code)
            ?? throw new NotFoundException("The coupon does not exist.");
        var now = DateTime.UtcNow;
        var offers = await _productOffers.GetByReferencesAsync(
            [.. cart.Items.Select(item => item.Reference)], now);
        var products = offers.Select(offer => offer.Product).ToList();
        var promotions = offers.Select(offer => offer.Promotion).OfType<Promotion>().ToList();
        _cartPricing.Calculate(cart, products, promotions, coupon, null, now);

        cart.ApplyCoupon(coupon);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveCouponAsync(Guid ownerId)
    {
        var cart = await _cartRepository.GetByOwnerAsync(ownerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of owner {ownerId} does not exist.");
        }

        cart.RemoveCoupon();
        await _unitOfWork.SaveChangesAsync();
    }
}
