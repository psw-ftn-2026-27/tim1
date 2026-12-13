using Identity.Contracts;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Application.Receipts;
using Payment.Application.ShoppingCarts;
using Payment.Application.Wallets;
using Payment.Application.Wishlists;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.Checkout;

public sealed class CheckoutService
{
    private readonly IShoppingCartRepository _cartRepository;
    private readonly ProductOffers _productOffers;
    private readonly IWalletRepository _walletRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly IWishlistRepository _wishlistRepository;
    private readonly IReceiptRepository _receiptRepository;
    private readonly IReceiptSender _receiptSender;
    private readonly IIdentityApi _identityApi;
    private readonly CheckoutDiscounts _discounts;
    private readonly CartCheckout _cartCheckout;
    private readonly IUnitOfWork _unitOfWork;

    public CheckoutService(
        IShoppingCartRepository cartRepository,
        ProductOffers productOffers,
        IWalletRepository walletRepository,
        IPurchaseRepository purchaseRepository,
        IWishlistRepository wishlistRepository,
        IReceiptRepository receiptRepository,
        IReceiptSender receiptSender,
        IIdentityApi identityApi,
        CheckoutDiscounts discounts,
        CartCheckout cartCheckout,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _productOffers = productOffers;
        _walletRepository = walletRepository;
        _purchaseRepository = purchaseRepository;
        _wishlistRepository = wishlistRepository;
        _receiptRepository = receiptRepository;
        _receiptSender = receiptSender;
        _identityApi = identityApi;
        _discounts = discounts;
        _cartCheckout = cartCheckout;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Pays for everything the customer has in their cart. The wallets, the purchases and the
    /// emptied cart are written by the single save at the end, together with the bought tours
    /// taken off the customer's wishlist, so a checkout the domain refuses leaves the database
    /// untouched. The coupon and the gift card, when given, are looked up here and spent by the
    /// domain, which prices the cart itself instead of trusting a price from the client, at the
    /// moment of the payment and with the promotion that applies then.
    /// The receipt of the checkout is saved with the rest and mailed to the buyer only after the
    /// save, so a refused checkout sends nothing and a failed mail never undoes the purchase.
    /// </summary>
    public async Task CheckoutAsync(Guid customerId, string? couponCode, Guid? giftCardId)
    {
        var cart = await _cartRepository.GetByOwnerAsync(customerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of owner {customerId} does not exist.");
        }

        var references = cart.Items.Select(item => item.Reference).ToList();
        var offers = await OffersOfAsync(references);
        var products = offers.Select(offer => offer.Product).ToList();
        var promotions = offers.Select(offer => offer.Promotion).OfType<Promotion>().ToList();
        var buyerWallet = await WalletOfAsync(customerId);
        var sellerWallets = await SellerWalletsOfAsync(products);
        var ownedPurchases = await _purchaseRepository.GetOfBuyerAsync(customerId, references);

        var coupon = await _discounts.FindCouponAsync(couponCode);
        var giftCard = await _discounts.FindGiftCardAsync(giftCardId);

        var result = _cartCheckout.Checkout(
            cart, products, promotions, buyerWallet, sellerWallets, ownedPurchases, coupon, giftCard);
        foreach (var purchase in result.Purchases)
        {
            _purchaseRepository.Add(purchase);
        }
        _receiptRepository.Add(result.Receipt);

        var wishlist = await _wishlistRepository.GetByOwnerAsync(customerId);
        wishlist?.MarkPurchased(references);

        await _unitOfWork.SaveChangesAsync();

        var buyerEmail = await _identityApi.GetEmailAsync(customerId);
        if (buyerEmail is not null)
        {
            _receiptSender.Send(result.Receipt, buyerEmail);
        }
    }

    /// <summary>
    /// The products the cart items stand for, each with the promotion that applies to it now; an
    /// item the offer no longer holds is an error.
    /// </summary>
    private async Task<List<OfferedProduct>> OffersOfAsync(IReadOnlyList<ProductReference> references)
    {
        var offers = await _productOffers.GetByReferencesAsync(references, DateTime.UtcNow);

        var missing = references.FirstOrDefault(reference =>
            !offers.Any(offer => offer.Product.Reference == reference));
        if (missing is not null)
        {
            throw new NotFoundException($"Product {missing.EntityType} {missing.EntityId} is not registered.");
        }

        return offers;
    }

    /// <summary>The wallet of every owner who earns from the cart, one entry per owner.</summary>
    private async Task<IReadOnlyDictionary<Guid, Wallet>> SellerWalletsOfAsync(IReadOnlyList<Product> products)
    {
        var sellerWallets = new Dictionary<Guid, Wallet>();
        foreach (var ownerId in products.Select(product => product.OwnerId).Distinct())
        {
            sellerWallets.Add(ownerId, await WalletOfAsync(ownerId));
        }

        return sellerWallets;
    }

    /// <summary>
    /// The wallet of an owner, opened empty when they have none, the way a top-up request opens
    /// one. An owner who sells first gets their wallet here; a customer who buys first gets an
    /// empty one, so the domain refuses the payment for want of funds.
    /// </summary>
    private async Task<Wallet> WalletOfAsync(Guid ownerId)
    {
        var wallet = await _walletRepository.GetByOwnerAsync(ownerId);
        if (wallet is null)
        {
            wallet = new Wallet(ownerId);
            _walletRepository.Add(wallet);
        }

        return wallet;
    }
}
