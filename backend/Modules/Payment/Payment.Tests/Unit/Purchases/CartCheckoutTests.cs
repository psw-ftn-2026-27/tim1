using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Purchases;

public class CartCheckoutTests
{
    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000001"));

    private static readonly ProductReference MountainRide =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000002"));

    private const string FortressTourName = "Walk around the Petrovaradin fortress";
    private const string MountainRideName = "Ride across Fruska gora";

    private static readonly Guid Buyer = WellKnownUsers.Explorer;
    private static readonly Guid FortressTourOwner = WellKnownUsers.SecondExplorer;
    private static readonly Guid MountainRideOwner = Guid.Parse("90000000-0000-0000-0000-000000000001");

    private static ShoppingCart CreateCartWithBothTours()
    {
        var cart = new ShoppingCart(Buyer);
        cart.AddItem(FortressTour);
        cart.AddItem(MountainRide);
        return cart;
    }

    private static List<Product> CreateBothProducts()
    {
        return
        [
            new Product(FortressTour, FortressTourName, 1200m, FortressTourOwner),
            new Product(MountainRide, MountainRideName, 900m, MountainRideOwner)
        ];
    }

    private static Wallet CreateBuyerWallet()
    {
        var wallet = new Wallet(Buyer);
        wallet.Deposit(5000m);
        return wallet;
    }

    private static Dictionary<Guid, Wallet> CreateOwnerWallets()
    {
        return new Dictionary<Guid, Wallet>
        {
            [FortressTourOwner] = new Wallet(FortressTourOwner),
            [MountainRideOwner] = new Wallet(MountainRideOwner)
        };
    }

    private static CartCheckout CreateCheckout() => new(new CartPricing(new PromotionPricing()));

    private static Promotion CreatePromotion(Product product, int percent) =>
        new(product.OwnerId, product.Id, percent, new PromotionPeriod(
            DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1)));

    [Fact]
    public void Bought_cart_takes_its_total_from_the_buyer_and_pays_every_owner_the_price_of_their_item()
    {
        var cart = CreateCartWithBothTours();
        var buyerWallet = CreateBuyerWallet();
        var ownerWallets = CreateOwnerWallets();

        CreateCheckout().Checkout(cart, CreateBothProducts(), [], buyerWallet, ownerWallets, []);

        buyerWallet.AvailableBalance.Should().Be(2900m);
        ownerWallets[FortressTourOwner].AvailableBalance.Should().Be(1200m);
        ownerWallets[MountainRideOwner].AvailableBalance.Should().Be(900m);
    }

    [Fact]
    public void Bought_cart_leaves_one_purchase_for_each_item_it_held()
    {
        var cart = CreateCartWithBothTours();
        var startedAt = DateTime.UtcNow;

        var purchases = CreateCheckout().Checkout(
            cart, CreateBothProducts(), [], CreateBuyerWallet(), CreateOwnerWallets(), []).Purchases;

        purchases.Should().HaveCount(2);
        var fortressPurchase = purchases.Single(purchase => purchase.Reference == FortressTour);
        fortressPurchase.BuyerId.Should().Be(Buyer);
        fortressPurchase.Price.Should().Be(1200m);
        fortressPurchase.PurchasedAt.Should().BeOnOrAfter(startedAt);
        purchases.Should().ContainSingle(purchase =>
            purchase.Reference == MountainRide && purchase.BuyerId == Buyer && purchase.Price == 900m);
    }

    [Fact]
    public void Bought_cart_is_left_empty()
    {
        var cart = CreateCartWithBothTours();

        CreateCheckout().Checkout(cart, CreateBothProducts(), [], CreateBuyerWallet(), CreateOwnerWallets(), []);

        cart.Items.Should().BeEmpty();
    }

    [Fact]
    public void Item_on_promotion_is_charged_at_its_promotional_price_and_earns_its_owner_that_much()
    {
        var cart = CreateCartWithBothTours();
        var products = CreateBothProducts();
        var promotion = CreatePromotion(products[0], 25);
        var buyerWallet = CreateBuyerWallet();
        var ownerWallets = CreateOwnerWallets();

        var purchases = CreateCheckout().Checkout(
            cart, products, [promotion], buyerWallet, ownerWallets, []).Purchases;

        buyerWallet.AvailableBalance.Should().Be(3200m);
        ownerWallets[FortressTourOwner].AvailableBalance.Should().Be(900m);
        purchases.Single(purchase => purchase.Reference == FortressTour).Price.Should().Be(900m);
    }

    [Fact]
    public void Cart_holding_a_product_the_buyer_already_owns_is_not_bought()
    {
        var cart = CreateCartWithBothTours();
        var buyerWallet = CreateBuyerWallet();
        var ownerWallets = CreateOwnerWallets();
        Purchase[] ownedPurchases = [new Purchase(Buyer, FortressTour, 1200m)];

        var buying = () => CreateCheckout().Checkout(
            cart, CreateBothProducts(), [], buyerWallet, ownerWallets, ownedPurchases);

        buying.Should().Throw<DomainException>();
        cart.Items.Should().HaveCount(2);
        buyerWallet.AvailableBalance.Should().Be(5000m);
        ownerWallets[FortressTourOwner].AvailableBalance.Should().Be(0);
        ownerWallets[MountainRideOwner].AvailableBalance.Should().Be(0);
    }

    [Fact]
    public void Empty_cart_is_not_bought()
    {
        var cart = new ShoppingCart(Buyer);
        var buyerWallet = CreateBuyerWallet();

        var buying = () => CreateCheckout().Checkout(cart, [], [], buyerWallet, CreateOwnerWallets(), []);

        buying.Should().Throw<DomainException>();
        buyerWallet.AvailableBalance.Should().Be(5000m);
        buyerWallet.Transactions.Should().NotContain(transaction =>
            transaction.Type == TransactionType.Purchase);
    }

    [Fact]
    public void Gift_card_lowers_only_what_the_buyer_pays_and_the_sellers_still_earn_the_full_price()
    {
        var cart = CreateCartWithBothTours();
        var buyerWallet = CreateBuyerWallet();
        var ownerWallets = CreateOwnerWallets();
        var giftCard = new GiftCard(FortressTourOwner, Buyer, 1000m, "Enjoy the tours!");

        CreateCheckout().Checkout(cart, CreateBothProducts(), [], buyerWallet, ownerWallets, [], null, giftCard);

        buyerWallet.AvailableBalance.Should().Be(3900m);
        ownerWallets[FortressTourOwner].AvailableBalance.Should().Be(1200m);
        ownerWallets[MountainRideOwner].AvailableBalance.Should().Be(900m);
        giftCard.UsedAt.Should().NotBeNull();
    }

    [Fact]
    public void Coupon_lowers_the_price_the_buyer_pays_and_the_seller_earns_and_the_purchase_remembers_it()
    {
        var cart = CreateCartWithBothTours();
        var buyerWallet = CreateBuyerWallet();
        var ownerWallets = CreateOwnerWallets();
        var coupon = new Coupon(FortressTourOwner, null, 25, DateTime.UtcNow.AddDays(7));

        var purchases = CreateCheckout().Checkout(
            cart, CreateBothProducts(), [], buyerWallet, ownerWallets, [], coupon, null).Purchases;

        buyerWallet.AvailableBalance.Should().Be(3200m);
        ownerWallets[FortressTourOwner].AvailableBalance.Should().Be(900m);
        ownerWallets[MountainRideOwner].AvailableBalance.Should().Be(900m);
        var discounted = purchases.Single(purchase => purchase.Reference == FortressTour);
        discounted.CouponId.Should().Be(coupon.Id);
        discounted.CouponDiscount.Should().Be(300m);
        coupon.UsedAt.Should().NotBeNull();
    }

    [Fact]
    public void Receipt_of_the_checkout_shows_what_the_coupon_and_the_gift_card_took_and_what_the_wallet_paid()
    {
        var cart = CreateCartWithBothTours();
        var coupon = new Coupon(FortressTourOwner, null, 25, DateTime.UtcNow.AddDays(7));
        var giftCard = new GiftCard(FortressTourOwner, Buyer, 1000m, "Enjoy the tours!");

        var result = CreateCheckout().Checkout(
            cart, CreateBothProducts(), [], CreateBuyerWallet(), CreateOwnerWallets(), [], coupon, giftCard);

        var receipt = result.Receipt;
        receipt.BuyerId.Should().Be(Buyer);
        receipt.Lines.Should().ContainSingle(line =>
            line.Reference == FortressTour && line.Name == FortressTourName && line.RegularPrice == 1200m && line.PaidPrice == 900m);
        receipt.Lines.Should().ContainSingle(line =>
            line.Reference == MountainRide && line.RegularPrice == 900m && line.PaidPrice == 900m);
        receipt.CouponCode.Should().Be(coupon.Code);
        receipt.CouponDiscount.Should().Be(300m);
        receipt.GiftCardAmount.Should().Be(1000m);
        receipt.WalletAmount.Should().Be(800m);
        receipt.Total.Should().Be(1800m);
        result.Purchases.Should().OnlyContain(purchase => purchase.ReceiptId == receipt.Id);
    }
}
