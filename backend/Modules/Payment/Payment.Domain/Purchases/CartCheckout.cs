using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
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
/// An optional coupon and gift card lower the price, as <see cref="CartPricing"/> works out, and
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

        var ownedItem = cart.Items.FirstOrDefault(cartItem =>
            ownedPurchases.Any(purchase => purchase.Reference == cartItem.Reference));
        if (ownedItem is not null)
        {
            throw new DomainException($"You already own {ownedItem.Name}.");
        }

        var now = DateTime.UtcNow;
        var price = _cartPricing.Calculate(cart, products, coupon, giftCard, now);
        coupon?.Use(now);
        giftCard?.Use(cart.OwnerId, now);

        var cardLeft = price.CardDiscount;
        var lines = new List<ReceiptLine>();
        foreach (var item in cart.Items)
        {
            var itemPrice = item.Price - CouponDiscountOn(item, price);
            var cardShare = Math.Min(cardLeft, itemPrice);
            cardLeft -= cardShare;

            var soldProduct = products.Single(product => product.Reference == item.Reference);
            Pay(item, itemPrice, cardShare, buyerWallet, sellerWallets[soldProduct.OwnerId], soldProduct.OwnerId);

            lines.Add(new ReceiptLine(item.Reference, item.Name, item.Price, itemPrice));
        }

        var receipt = new Receipt(
            cart.OwnerId, now, lines, coupon?.Code, price.CouponDiscount, price.CardDiscount, price.FinalPrice);
        var purchases = cart.Items
            .Select(item => new Purchase(
                cart.OwnerId,
                item.Reference,
                item.Price - CouponDiscountOn(item, price),
                item.Reference == price.CouponReference ? coupon!.Id : null,
                CouponDiscountOn(item, price),
                receipt.Id))
            .ToList();

        cart.Clear();
        return new CheckoutResult(purchases, receipt);
    }

    /// <summary>What the coupon takes off the item: its whole discount on the item it lowers, nothing on the rest.</summary>
    private static decimal CouponDiscountOn(OrderItem item, PriceBreakdown price)
    {
        return item.Reference == price.CouponReference ? price.CouponDiscount : 0m;
    }

    /// <summary>The seller earns the whole item price; the buyer pays it less the share of the card.</summary>
    private static void Pay(
        OrderItem item, decimal itemPrice, decimal cardShare, Wallet buyerWallet, Wallet sellerWallet, Guid sellerId)
    {
        buyerWallet.PayFor(item.Reference, item.Name, itemPrice - cardShare, sellerId);
        sellerWallet.ReceivePayment(item.Reference, item.Name, itemPrice);
    }
}
