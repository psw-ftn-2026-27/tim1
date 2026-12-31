using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Checkout;
using Payment.Domain.Wallets;
using Payment.Domain.Wishlists;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Checkout;

public class CheckoutCommandTests : BaseIntegrationTest
{
    public CheckoutCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Bought_cart_pays_every_owner_leaves_the_purchases_behind_and_stays_empty()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var total = PromotionSeed.RunningPromotionPrice + ProductSeed.TourOfAForgottenOwner.Price;

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var buyersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id);
        buyersWallet.AvailableBalance.Should().Be(WalletSeed.BuyersWallet.AvailableBalance - total);
        var ownersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ProductOwnersWallet.Id);
        ownersWallet.AvailableBalance.Should().Be(
            WalletSeed.ProductOwnersWallet.AvailableBalance + PromotionSeed.RunningPromotionPrice);
        var forgottenOwnersWallet = assertContext.Wallets.Single(wallet =>
            wallet.OwnerId == ProductSeed.TourOfAForgottenOwner.OwnerId);
        forgottenOwnersWallet.AvailableBalance.Should().Be(ProductSeed.TourOfAForgottenOwner.Price);
        var purchases = assertContext.Purchases
            .Where(purchase => purchase.BuyerId == DemoUsers.SecondExplorer)
            .ToList();
        purchases.Should().HaveCount(ShoppingCartSeed.BuyersCart.Items.Count);
        purchases.Should().ContainSingle(purchase =>
            purchase.Reference == ProductSeed.DemoExplorersTour.Reference
            && purchase.Price == PromotionSeed.RunningPromotionPrice);
        purchases.Should().ContainSingle(purchase =>
            purchase.Reference == ProductSeed.TourOfAForgottenOwner.Reference
            && purchase.Price == ProductSeed.TourOfAForgottenOwner.Price);
        assertContext.ShoppingCarts.Single(cart => cart.OwnerId == DemoUsers.SecondExplorer)
            .Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Buyer_gets_one_payment_transaction_for_each_bought_item_naming_the_product()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var buyersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id);
        var payments = buyersWallet.Transactions
            .Where(transaction => transaction.Type == TransactionType.Purchase)
            .ToList();
        payments.Should().HaveCount(ShoppingCartSeed.BuyersCart.Items.Count);
        payments.Should().ContainSingle(payment =>
            payment.ProductName == ProductSeed.DemoExplorersTour.Name
            && payment.Amount == PromotionSeed.RunningPromotionPrice);
        payments.Should().ContainSingle(payment =>
            payment.ProductName == ProductSeed.TourOfAForgottenOwner.Name
            && payment.Amount == ProductSeed.TourOfAForgottenOwner.Price);
    }

    [Fact]
    public async Task Coupon_made_for_another_user_is_refused_and_no_money_moves()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var dto = new CheckoutDto(ScratchCardSeed.AnotherUsersCoupon.Code, null);

        var response = await client.PostAsJsonAsync("/api/payment/cart/checkout", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id)
            .AvailableBalance.Should().Be(WalletSeed.BuyersWallet.AvailableBalance);
        assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ProductOwnersWallet.Id)
            .AvailableBalance.Should().Be(WalletSeed.ProductOwnersWallet.AvailableBalance);
    }

    [Fact]
    public async Task Bought_tour_leaves_the_wishlist_of_the_buyer()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedWishlist = assertContext.Wishlists.Single(wishlist =>
            wishlist.Id == WishlistSeed.BuyersWishlist.Id);
        var item = storedWishlist.Items.Single(storedItem =>
            storedItem.Reference == ProductSeed.DemoExplorersTour.Reference);
        item.RemovedAt.Should().NotBeNull();
        item.RemovalReason.Should().Be(WishlistRemovalReason.Purchased);
    }

    [Fact]
    public async Task Customer_whose_balance_is_below_the_total_of_their_cart_buys_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var purchaseCountBefore = arrangeContext.Purchases.Count();
        var receiptCountBefore = arrangeContext.Receipts.Count();

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Count().Should().Be(purchaseCountBefore);
        assertContext.Receipts.Count().Should().Be(receiptCountBefore);
        var customersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ExplorersWallet.Id);
        customersWallet.AvailableBalance.Should().Be(WalletSeed.ExplorersWallet.AvailableBalance);
        customersWallet.Transactions.Should().BeEmpty();
        var ownersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ProductOwnersWallet.Id);
        ownersWallet.AvailableBalance.Should().Be(WalletSeed.ProductOwnersWallet.AvailableBalance);
        ownersWallet.Transactions.Should().BeEmpty();
        assertContext.ShoppingCarts.Single(cart => cart.OwnerId == WellKnownUsers.Explorer)
            .Items.Should().HaveCount(ShoppingCartSeed.ExplorersCart.Items.Count);
    }

    [Fact]
    public async Task Cart_holding_a_product_the_customer_already_bought_is_not_bought()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var purchaseCountBefore = arrangeContext.Purchases.Count();

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Count().Should().Be(purchaseCountBefore);
        var customersWallet = assertContext.Wallets.Single(wallet =>
            wallet.Id == WalletSeed.SecondExplorersWallet.Id);
        customersWallet.AvailableBalance.Should().Be(WalletSeed.SecondExplorersWallet.AvailableBalance);
        customersWallet.Transactions.Should().HaveCount(WalletSeed.SecondExplorersWallet.Transactions.Count);
        assertContext.ShoppingCarts.Single(cart => cart.OwnerId == WellKnownUsers.SecondExplorer)
            .Items.Should().HaveCount(ShoppingCartSeed.SecondExplorersCart.Items.Count);
    }

    [Fact]
    public async Task Cart_holding_a_product_that_is_not_registered_is_not_bought()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var purchaseCountBefore = arrangeContext.Purchases.Count();

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Count().Should().Be(purchaseCountBefore);
        var customersWallet = assertContext.Wallets.Single(wallet =>
            wallet.Id == WalletSeed.ProductOwnersWallet.Id);
        customersWallet.AvailableBalance.Should().Be(WalletSeed.ProductOwnersWallet.AvailableBalance);
        assertContext.ShoppingCarts.Single(cart => cart.OwnerId == DemoUsers.Explorer)
            .Items.Should().HaveCount(ShoppingCartSeed.CartWithAnUnregisteredProduct.Items.Count);
    }

    [Fact]
    public async Task Cart_bought_with_a_coupon_and_a_gift_card_is_paid_lower_and_spends_both()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var coupon = CouponSeed.DemoExplorersTourCoupon;
        var giftCard = GiftCardSeed.ExplorersGiftCardForSecondExplorer;
        var couponDiscount = PromotionSeed.RunningPromotionPrice * coupon.Percent / 100m;
        var total = PromotionSeed.RunningPromotionPrice + ProductSeed.TourOfAForgottenOwner.Price;
        var finalPrice = total - couponDiscount - giftCard.Amount;

        var response = await client.PostAsJsonAsync(
            "/api/payment/cart/checkout", new CheckoutDto(coupon.Code, giftCard.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var buyersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id);
        buyersWallet.AvailableBalance.Should().Be(WalletSeed.BuyersWallet.AvailableBalance - finalPrice);
        var ownersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ProductOwnersWallet.Id);
        ownersWallet.AvailableBalance.Should().Be(
            WalletSeed.ProductOwnersWallet.AvailableBalance + PromotionSeed.RunningPromotionPrice - couponDiscount);
        var purchase = assertContext.Purchases.Single(purchase =>
            purchase.BuyerId == DemoUsers.SecondExplorer
            && purchase.Reference.EntityId == ProductSeed.DemoExplorersTour.Reference.EntityId);
        purchase.CouponId.Should().Be(coupon.Id);
        purchase.CouponDiscount.Should().Be(couponDiscount);
        purchase.Price.Should().Be(PromotionSeed.RunningPromotionPrice - couponDiscount);
        assertContext.Coupons.Single(stored => stored.Id == coupon.Id).UsedAt.Should().NotBeNull();
        assertContext.GiftCards.Single(stored => stored.Id == giftCard.Id).UsedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Bought_cart_leaves_one_receipt_tying_its_purchases_and_mails_it_to_the_buyer()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var coupon = CouponSeed.DemoExplorersTourCoupon;
        var giftCard = GiftCardSeed.ExplorersGiftCardForSecondExplorer;
        var couponDiscount = PromotionSeed.RunningPromotionPrice * coupon.Percent / 100m;
        var total = PromotionSeed.RunningPromotionPrice + ProductSeed.TourOfAForgottenOwner.Price - couponDiscount;
        var mailsBefore = Factory.Emails.SentTo(DemoUsers.SecondExplorerEmail).Count;

        var response = await client.PostAsJsonAsync(
            "/api/payment/cart/checkout", new CheckoutDto(coupon.Code, giftCard.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var receipt = assertContext.Receipts.Single(receipt => receipt.BuyerId == DemoUsers.SecondExplorer);
        receipt.Lines.Should().HaveCount(ShoppingCartSeed.BuyersCart.Items.Count);
        receipt.CouponCode.Should().Be(coupon.Code);
        receipt.CouponDiscount.Should().Be(couponDiscount);
        receipt.GiftCardAmount.Should().Be(giftCard.Amount);
        receipt.WalletAmount.Should().Be(total - giftCard.Amount);
        receipt.Total.Should().Be(total);
        assertContext.Purchases
            .Where(purchase => purchase.BuyerId == DemoUsers.SecondExplorer)
            .Should().OnlyContain(purchase => purchase.ReceiptId == receipt.Id);
        var mails = Factory.Emails.SentTo(DemoUsers.SecondExplorerEmail);
        mails.Should().HaveCount(mailsBefore + 1);
        mails.Last().Subject.Should().Contain(receipt.Number);
    }

    [Fact]
    public async Task Coupon_code_that_does_not_exist_stops_the_purchase()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var purchaseCountBefore = arrangeContext.Purchases.Count();

        var response = await client.PostAsJsonAsync(
            "/api/payment/cart/checkout", new CheckoutDto("NOSUCHCD", null));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Count().Should().Be(purchaseCountBefore);
        var buyersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id);
        buyersWallet.AvailableBalance.Should().Be(WalletSeed.BuyersWallet.AvailableBalance);
        assertContext.ShoppingCarts.Single(cart => cart.OwnerId == DemoUsers.SecondExplorer)
            .Items.Should().HaveCount(ShoppingCartSeed.BuyersCart.Items.Count);
    }

    [Fact]
    public async Task Used_coupon_stops_the_purchase_and_spends_nothing()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var coupon = CouponSeed.ForgottenOwnersUsedCoupon;
        var giftCard = GiftCardSeed.ExplorersGiftCardForSecondExplorer;
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var purchaseCountBefore = arrangeContext.Purchases.Count();

        var response = await client.PostAsJsonAsync(
            "/api/payment/cart/checkout", new CheckoutDto(coupon.Code, giftCard.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Count().Should().Be(purchaseCountBefore);
        assertContext.GiftCards.Single(stored => stored.Id == giftCard.Id).UsedAt.Should().BeNull();
        var buyersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id);
        buyersWallet.AvailableBalance.Should().Be(WalletSeed.BuyersWallet.AvailableBalance);
    }

    [Fact]
    public async Task Anonymous_user_cannot_buy_a_cart()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_buy_a_cart()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Customer_who_has_not_confirmed_their_email_buys_nothing()
    {
        var client = Factory.CreateClientWithUnconfirmedEmailFor(DemoUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Should().NotContain(purchase => purchase.BuyerId == DemoUsers.SecondExplorer);
        var buyersWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id);
        buyersWallet.AvailableBalance.Should().Be(WalletSeed.BuyersWallet.AvailableBalance);
    }

    [Fact]
    public async Task Bought_cart_forgets_its_coupon()
    {
        var cart = ShoppingCartSeed.CartWithACoupon;
        var client = Factory.CreateClientFor(cart.OwnerId, "explorer");
        var dto = new CheckoutDto(cart.CouponCode, null);

        var response = await client.PostAsJsonAsync("/api/payment/cart/checkout", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(stored => stored.Id == cart.Id).CouponCode.Should().BeNull();
    }

    [Fact]
    public async Task Cart_remembering_an_expired_coupon_is_paid_without_it()
    {
        var cart = ShoppingCartSeed.CartWithAnExpiredCoupon;
        var client = Factory.CreateClientFor(cart.OwnerId, "explorer");

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(stored => stored.Id == cart.Id).CouponCode.Should().BeNull();
        assertContext.Purchases.Single(purchase => purchase.BuyerId == cart.OwnerId).CouponId.Should().BeNull();
    }

    [Fact]
    public async Task Cart_without_the_tour_of_its_coupon_is_paid_without_the_coupon()
    {
        var cart = ShoppingCartSeed.CartWithoutTheTourOfItsCoupon;
        var client = Factory.CreateClientFor(cart.OwnerId, "explorer");

        var response = await client.PostAsync("/api/payment/cart/checkout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Purchases.Single(purchase => purchase.BuyerId == cart.OwnerId).CouponId.Should().BeNull();
        assertContext.Coupons.Single(coupon => coupon.Id == CouponSeed.DemoExplorersTourCoupon.Id)
            .UsedAt.Should().BeNull();
    }
}
