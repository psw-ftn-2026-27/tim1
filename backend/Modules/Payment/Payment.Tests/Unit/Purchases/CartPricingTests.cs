using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Purchases;

public class CartPricingTests
{
    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000001"));

    private static readonly ProductReference MountainRide =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000002"));

    private static readonly ProductReference CityWalk =
        new(ProductType.Tour, Guid.Parse("40000000-0000-0000-0000-000000000003"));

    private static readonly Guid Buyer = WellKnownUsers.Explorer;
    private static readonly Guid Seller = WellKnownUsers.SecondExplorer;
    private static readonly Guid OtherSeller = Guid.Parse("90000000-0000-0000-0000-000000000001");

    private static readonly Product Fortress = new(FortressTour, "Walk around the Petrovaradin fortress", 1200m, Seller);
    private static readonly Product Ride = new(MountainRide, "Ride across Fruska gora", 900m, Seller);
    private static readonly Product Walk = new(CityWalk, "Walk through the old town", 2000m, OtherSeller);

    private static List<Product> CreateProducts() => [Fortress, Ride, Walk];

    private static CartPricing CreatePricing() => new(new PromotionPricing());

    private static ShoppingCart CreateCartWithAllTours()
    {
        var cart = new ShoppingCart(Buyer);
        cart.AddItem(FortressTour);
        cart.AddItem(MountainRide);
        cart.AddItem(CityWalk);
        return cart;
    }

    private static ShoppingCart CreateCartWithTheRideAlone()
    {
        var cart = new ShoppingCart(Buyer);
        cart.AddItem(MountainRide);
        return cart;
    }

    private static Coupon CreateCoupon(Guid? productId, int percent) =>
        new(Seller, productId, percent, DateTime.UtcNow.AddDays(7));

    private static GiftCard CreateGiftCard(decimal amount) =>
        new(Seller, Buyer, amount, "Enjoy the tours!");

    private static Promotion CreatePromotion(Product product, int percent) =>
        new(product.OwnerId, product.Id, percent, new PromotionPeriod(
            DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1)));

    [Fact]
    public void Cart_comes_to_what_its_items_cost_now()
    {
        var cart = CreateCartWithAllTours();

        var total = CreatePricing().Total(cart, CreateProducts(), [], DateTime.UtcNow);

        total.Should().Be(4100m);
    }

    [Fact]
    public void Cart_without_items_comes_to_nothing()
    {
        var cart = new ShoppingCart(Buyer);

        var total = CreatePricing().Total(cart, CreateProducts(), [], DateTime.UtcNow);

        total.Should().Be(0);
    }

    [Fact]
    public void Item_whose_product_is_on_promotion_counts_at_the_promotional_price()
    {
        var cart = CreateCartWithAllTours();
        var promotion = CreatePromotion(Ride, 25);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [promotion], null, null, DateTime.UtcNow);

        price.Total.Should().Be(3875m);
        price.FinalPrice.Should().Be(3875m);
    }

    [Fact]
    public void Coupon_tied_to_a_product_lowers_the_price_of_that_product_by_its_percent()
    {
        var cart = CreateCartWithAllTours();
        var coupon = CreateCoupon(Ride.Id, 25);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [], coupon, null, DateTime.UtcNow);

        price.CouponReference.Should().Be(MountainRide);
        price.CouponDiscount.Should().Be(225m);
        price.Total.Should().Be(4100m);
        price.FinalPrice.Should().Be(3875m);
    }

    [Fact]
    public void Coupon_takes_its_percent_off_the_promotional_price_so_the_two_discounts_multiply()
    {
        var cart = CreateCartWithTheRideAlone();
        var promotion = CreatePromotion(Ride, 50);
        var coupon = CreateCoupon(Ride.Id, 10);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [promotion], coupon, null, DateTime.UtcNow);

        price.Total.Should().Be(450m);
        price.CouponDiscount.Should().Be(45m);
        price.FinalPrice.Should().Be(405m);
    }

    [Fact]
    public void Coupon_tied_to_no_product_lowers_the_dearest_item_of_its_owner()
    {
        var cart = CreateCartWithAllTours();
        var coupon = CreateCoupon(null, 10);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [], coupon, null, DateTime.UtcNow);

        price.CouponReference.Should().Be(FortressTour);
        price.CouponDiscount.Should().Be(120m);
        price.FinalPrice.Should().Be(3980m);
    }

    [Fact]
    public void Coupon_tied_to_no_product_measures_the_dearest_item_by_its_promotional_price()
    {
        var cart = CreateCartWithAllTours();
        var promotion = CreatePromotion(Fortress, 50);
        var coupon = CreateCoupon(null, 10);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [promotion], coupon, null, DateTime.UtcNow);

        price.CouponReference.Should().Be(MountainRide);
        price.CouponDiscount.Should().Be(90m);
    }

    [Fact]
    public void Coupon_for_a_product_that_is_not_in_the_cart_does_not_apply()
    {
        var cart = CreateCartWithTheRideAlone();
        var coupon = CreateCoupon(Fortress.Id, 25);

        var pricing = () => CreatePricing().Calculate(cart, CreateProducts(), [], coupon, null, DateTime.UtcNow);

        pricing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Item_no_product_stands_for_any_more_has_no_price()
    {
        var cart = CreateCartWithAllTours();

        var pricing = () => CreatePricing().Calculate(cart, [Fortress, Ride], [], null, null, DateTime.UtcNow);

        pricing.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Gift_card_lowers_the_price_of_the_cart_after_the_coupon()
    {
        var cart = CreateCartWithAllTours();
        var coupon = CreateCoupon(Ride.Id, 25);
        var giftCard = CreateGiftCard(100m);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [], coupon, giftCard, DateTime.UtcNow);

        price.CardDiscount.Should().Be(100m);
        price.CardLost.Should().Be(0);
        price.FinalPrice.Should().Be(3775m);
    }

    [Fact]
    public void Gift_card_above_the_price_of_the_cart_makes_it_free_and_the_rest_of_the_card_is_lost()
    {
        var cart = CreateCartWithTheRideAlone();
        var giftCard = CreateGiftCard(1000m);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [], null, giftCard, DateTime.UtcNow);

        price.CardDiscount.Should().Be(900m);
        price.FinalPrice.Should().Be(0);
        price.CardLost.Should().Be(100m);
    }

    [Fact]
    public void Coupon_that_has_expired_is_not_priced()
    {
        var cart = CreateCartWithAllTours();
        var coupon = CreateCoupon(Ride.Id, 25);

        var pricing = () => CreatePricing().Calculate(
            cart, CreateProducts(), [], coupon, null, DateTime.UtcNow.AddDays(8));

        pricing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Gift_card_that_has_expired_is_not_priced()
    {
        var cart = CreateCartWithTheRideAlone();
        var giftCard = CreateGiftCard(100m);

        var pricing = () => CreatePricing().Calculate(
            cart, CreateProducts(), [], null, giftCard, giftCard.ExpiresAt.AddDays(1));

        pricing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Coupon_discount_is_rounded_to_cents_away_from_zero()
    {
        var cheapTour = new Product(CityWalk, "Walk through the old town", 12.50m, Seller);
        var cart = new ShoppingCart(Buyer);
        cart.AddItem(CityWalk);
        var coupon = CreateCoupon(cheapTour.Id, 25);

        var price = CreatePricing().Calculate(cart, [cheapTour], [], coupon, null, DateTime.UtcNow);

        price.CouponDiscount.Should().Be(3.13m);
    }

    [Fact]
    public void Coupon_of_a_hundred_percent_makes_its_item_free()
    {
        var cart = CreateCartWithTheRideAlone();
        var coupon = CreateCoupon(Ride.Id, 100);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [], coupon, null, DateTime.UtcNow);

        price.FinalPrice.Should().Be(0);
    }

    [Fact]
    public void Gift_card_equal_to_the_price_of_the_cart_makes_it_free_and_loses_nothing()
    {
        var cart = CreateCartWithTheRideAlone();
        var giftCard = CreateGiftCard(900m);

        var price = CreatePricing().Calculate(cart, CreateProducts(), [], null, giftCard, DateTime.UtcNow);

        price.FinalPrice.Should().Be(0);
        price.CardLost.Should().Be(0);
    }
}
