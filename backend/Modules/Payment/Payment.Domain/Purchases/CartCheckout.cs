using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Receipts;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Purchases;

/// <summary>
/// Buys a whole cart at once: it refuses a cart holding something its owner already bought,
/// moves the price of every item from the customer's wallet to the wallet of the item's owner,
/// leaves one purchase behind for each item and empties the cart. The purchases are handed back
/// together with the receipt of the checkout, so the command that saves can store them.
/// Every item is charged what it costs at the moment of the payment, promotion counted. An
/// optional coupon and gift card lower the price, as <see cref="CartPricing"/> works out, and
/// are spent by the checkout. The coupon lowers the price of its item, which the seller earns
/// and the purchase keeps. The card lowers only what the buyer pays, taken from the items in
/// order, because the platform already holds the money the giver paid for it.
/// </summary>
public sealed class CartCheckout
{
    private readonly CartPricing _cartPricing;

    public CartCheckout(CartPricing cartPricing)
    {
        _cartPricing = cartPricing;
    }

    public CheckoutResult Checkout(
        ShoppingCart cart,
        IReadOnlyList<Product> products,
        IReadOnlyList<Promotion> promotions,
        Wallet buyerWallet,
        IReadOnlyDictionary<Guid, Wallet> sellerWallets,
        IReadOnlyList<Purchase> ownedPurchases,
        Coupon? coupon = null,
        GiftCard? giftCard = null)
    {
        if (cart.Items.Count == 0)
        {
            throw new DomainException("An empty cart cannot be bought.");
        }

        var ownedProduct = products.FirstOrDefault(product =>
            cart.Items.Any(cartItem => cartItem.Reference == product.Reference)
            && ownedPurchases.Any(purchase => purchase.Reference == product.Reference));
        if (ownedProduct is not null)
        {
            throw new DomainException($"You already own {ownedProduct.Name}.");
        }

        var now = DateTime.UtcNow;
        var price = _cartPricing.Calculate(cart, products, promotions, coupon, giftCard, now);
        coupon?.Use(now);
        giftCard?.Use(cart.OwnerId, now);

        var cardLeft = price.CardDiscount;
        var paidItems = new List<(OrderItem Item, decimal Price, decimal CouponDiscount)>();
        var lines = new List<ReceiptLine>();
        foreach (var item in cart.Items)
        {
            var couponDiscount = item.Reference == price.CouponReference ? price.CouponDiscount : 0m;
            var itemPrice = _cartPricing.PriceOf(item, products, promotions, now) - couponDiscount;
            var cardShare = Math.Min(cardLeft, itemPrice);
            cardLeft -= cardShare;

            var soldProduct = products.Single(product => product.Reference == item.Reference);
            Pay(soldProduct, itemPrice, cardShare, buyerWallet, sellerWallets[soldProduct.OwnerId]);

            paidItems.Add((item, itemPrice, couponDiscount));
            lines.Add(new ReceiptLine(item.Reference, soldProduct.Name, soldProduct.Price, itemPrice));
        }

        var receipt = new Receipt(
            cart.OwnerId, now, lines, coupon?.Code, price.CouponDiscount, price.CardDiscount, price.FinalPrice);
        var purchases = paidItems
            .Select(paid => new Purchase(
                cart.OwnerId,
                paid.Item.Reference,
                paid.Price,
                paid.Item.Reference == price.CouponReference ? coupon!.Id : null,
                paid.CouponDiscount,
                receipt.Id))
            .ToList();

        cart.Clear();
        return new CheckoutResult(purchases, receipt);
    }

    /// <summary>The seller earns the whole item price; the buyer pays it less the share of the card.</summary>
    private static void Pay(
        Product product, decimal itemPrice, decimal cardShare, Wallet buyerWallet, Wallet sellerWallet)
    {
        buyerWallet.PayFor(product.Reference, product.Name, itemPrice - cardShare, product.OwnerId);
        sellerWallet.ReceivePayment(product.Reference, product.Name, itemPrice);
    }
}
