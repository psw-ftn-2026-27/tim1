using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Checkout;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;
using Xunit.Abstractions;

namespace Payment.Tests.Integration.Checkout;

// Proba za analizu, nije predlog testa za repozitorijum.
public class ConcurrentCheckoutProbe : BaseIntegrationTest
{
    private readonly ITestOutputHelper _output;

    public ConcurrentCheckoutProbe(PaymentApiFactory factory, ITestOutputHelper output) : base(factory) => _output = output;

    // Dva zahteva su procitala isti kupon pre nego sto je ijedan sacuvao.
    [Fact]
    public void Coupon_read_by_two_checkouts_is_spent_only_once()
    {
        using var first = Factory.CreateContext<PaymentDbContext>();
        using var second = Factory.CreateContext<PaymentDbContext>();
        var id = CouponSeed.DemoExplorersTourCoupon.Id;
        var couponOfFirst = first.Coupons.Single(coupon => coupon.Id == id);
        var couponOfSecond = second.Coupons.Single(coupon => coupon.Id == id);
        couponOfFirst.Use(DateTime.UtcNow);
        first.SaveChanges();
        couponOfSecond.Use(DateTime.UtcNow);

        var secondSave = () => second.SaveChanges();

        secondSave.Should().Throw<Exception>();
    }

    // Dva kupca istovremeno placaju istom prodavcu.
    [Fact]
    public void Seller_paid_by_two_checkouts_at_once_earns_both_payments()
    {
        using var first = Factory.CreateContext<PaymentDbContext>();
        using var second = Factory.CreateContext<PaymentDbContext>();
        var id = WalletSeed.ProductOwnersWallet.Id;
        var walletOfFirst = first.Wallets.Single(wallet => wallet.Id == id);
        var walletOfSecond = second.Wallets.Single(wallet => wallet.Id == id);
        walletOfFirst.Deposit(100m);
        first.SaveChanges();
        walletOfSecond.Deposit(100m);
        second.SaveChanges();

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wallets.Single(wallet => wallet.Id == id).AvailableBalance.Should().Be(200m);
    }

    // Dvostruki klik: dva stvarna HTTP zahteva u isto vreme, 20 pokusaja.
    [Fact]
    public async Task Double_click_buys_the_cart_only_once()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var body = new CheckoutDto(CouponSeed.DemoExplorersTourCoupon.Code, GiftCardSeed.ExplorersGiftCardForSecondExplorer.Id);
        var doubled = 0;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Factory.Reseed<PaymentDbContext>(PaymentSeed.All);
            // Bez ovoga drugi zahtev obara jedinstveni indeks novcanika koji oba otvaraju, pa proba prolazi iz pogresnog razloga.
            using (var arrange = Factory.CreateContext<PaymentDbContext>())
            {
                arrange.Wallets.Add(new Payment.Domain.Wallets.Wallet(ProductSeed.TourOfAForgottenOwner.OwnerId));
                arrange.SaveChanges();
            }
            var responses = await Task.WhenAll(
                client.PostAsJsonAsync("/api/payment/cart/checkout", body),
                client.PostAsJsonAsync("/api/payment/cart/checkout", body));
            using var context = Factory.CreateContext<PaymentDbContext>();
            var purchases = context.Purchases.Count(purchase => purchase.BuyerId == DemoUsers.SecondExplorer);
            var paid = WalletSeed.BuyersWallet.AvailableBalance
                - context.Wallets.Single(wallet => wallet.Id == WalletSeed.BuyersWallet.Id).AvailableBalance;
            _output.WriteLine($"{attempt}: {string.Join(", ", responses.Select(r => (int)r.StatusCode))} kupovina={purchases} skinuto={paid}");
            if (responses.Count(r => r.StatusCode == HttpStatusCode.NoContent) == 2) doubled++;
        }
        doubled.Should().Be(0);
    }

    // Dva razlicita kupca u isto vreme placaju istu turu istim kuponom, 20 pokusaja.
    [Fact]
    public async Task Two_buyers_cannot_spend_the_same_coupon_and_the_seller_earns_every_sale()
    {
        var firstClient = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var secondClient = Factory.CreateClientFor(DemoUsers.ThirdExplorer, "explorer");
        var body = new CheckoutDto(CouponSeed.DemoExplorersTourCoupon.Code, null);
        var problems = 0;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Factory.Reseed<PaymentDbContext>(PaymentSeed.All);
            using (var arrange = Factory.CreateContext<PaymentDbContext>())
            {
                arrange.Wallets.Add(new Payment.Domain.Wallets.Wallet(ProductSeed.TourOfAForgottenOwner.OwnerId));
                var wallet = new Payment.Domain.Wallets.Wallet(DemoUsers.ThirdExplorer);
                wallet.Deposit(5000m);
                arrange.Wallets.Add(wallet);
                var cart = new Payment.Domain.ShoppingCarts.ShoppingCart(DemoUsers.ThirdExplorer);
                cart.AddItem(new Payment.Domain.Products.ProductReference(
                    Payment.Domain.Products.ProductType.Tour, ProductSeed.DemoExplorersTour.Reference.EntityId));
                arrange.ShoppingCarts.Add(cart);
                arrange.SaveChanges();
            }

            var responses = await Task.WhenAll(
                firstClient.PostAsJsonAsync("/api/payment/cart/checkout", body),
                secondClient.PostAsJsonAsync("/api/payment/cart/checkout", body));

            using var context = Factory.CreateContext<PaymentDbContext>();
            var couponUses = context.Purchases.Count(purchase => purchase.CouponId == CouponSeed.DemoExplorersTourCoupon.Id);
            var sold = context.Purchases
                .Where(purchase => purchase.Reference.EntityId == ProductSeed.DemoExplorersTour.Reference.EntityId
                    && (purchase.BuyerId == DemoUsers.SecondExplorer || purchase.BuyerId == DemoUsers.ThirdExplorer))
                .Sum(purchase => purchase.Price);
            var earned = context.Wallets.Single(wallet => wallet.Id == WalletSeed.ProductOwnersWallet.Id).AvailableBalance;
            _output.WriteLine($"REZ {attempt}: {string.Join(", ", responses.Select(r => (int)r.StatusCode))} kupon iskoriscen {couponUses}x, prodato za {sold}, prodavac dobio {earned}");
            if (couponUses > 1 || sold != earned) problems++;
        }
        problems.Should().Be(0);
    }

    // Kupon od 100%: cena je 0, novcanik prodavca se ne menja, pa ga stiti samo verzija kupona.
    [Fact]
    public async Task Free_coupon_is_spent_once_by_two_buyers()
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Factory.Reseed<PaymentDbContext>(PaymentSeed.All);
            var coupon = new Payment.Domain.Coupons.Coupon(
                DemoUsers.Explorer, ProductSeed.DemoExplorersTour.Id, 100, DateTime.UtcNow.AddDays(7));
            using (var arrange = Factory.CreateContext<PaymentDbContext>())
            {
                arrange.Coupons.Add(coupon);
                arrange.SaveChanges();
            }
            var body = new CheckoutDto(coupon.Code, null);
            var responses = await Task.WhenAll(
                Factory.CreateClientFor(ShoppingCartSeed.BuyersCart.OwnerId, "explorer").PostAsJsonAsync("/api/payment/cart/checkout", body),
                Factory.CreateClientFor(ShoppingCartSeed.OtherBuyersCart.OwnerId, "explorer").PostAsJsonAsync("/api/payment/cart/checkout", body));
            using var context = Factory.CreateContext<PaymentDbContext>();
            var uses = context.Purchases.Count(purchase => purchase.CouponId == coupon.Id);
            _output.WriteLine($"STO {attempt}: {string.Join(", ", responses.Select(r => (int)r.StatusCode))} iskoriscen {uses}x");
            uses.Should().Be(1);
        }
    }
}
