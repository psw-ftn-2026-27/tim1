using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Promotions;

public class PromotionPricingTests
{
    private static readonly DateTime Now = DateTime.UtcNow;
    private static readonly Guid Owner = WellKnownUsers.Explorer;

    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("60000000-0000-0000-0000-000000000001"));

    private static Product CreateTour(decimal price) =>
        new(FortressTour, "Walk around the Petrovaradin fortress", price, Owner);

    private static Promotion CreatePromotion(Product product, int percent, PromotionPeriod period) =>
        new(Owner, product.Id, percent, period, Now.AddDays(-30));

    [Fact]
    public void Promotion_that_applies_lowers_the_price_of_the_product_by_its_percent()
    {
        var product = CreateTour(1200m);
        var promotion = CreatePromotion(product, 25, new PromotionPeriod(Now.AddDays(-1), Now.AddDays(1)));

        var price = new PromotionPricing().PriceOf(product, [promotion], Now);

        price.Should().Be(900m);
    }

    [Fact]
    public void Promotional_price_is_rounded_to_cents_away_from_zero()
    {
        var product = CreateTour(12.55m);
        var promotion = CreatePromotion(product, 10, new PromotionPeriod(Now.AddDays(-1), Now.AddDays(1)));

        var price = new PromotionPricing().PriceOf(product, [promotion], Now);

        price.Should().Be(11.30m);
    }

    [Fact]
    public void Promotion_that_is_still_to_come_leaves_the_regular_price()
    {
        var product = CreateTour(1200m);
        var promotion = CreatePromotion(product, 25, new PromotionPeriod(Now.AddDays(1), Now.AddDays(3)));

        var price = new PromotionPricing().PriceOf(product, [promotion], Now);

        price.Should().Be(1200m);
    }

    [Fact]
    public void Promotion_that_is_over_leaves_the_regular_price()
    {
        var product = CreateTour(1200m);
        var promotion = CreatePromotion(product, 25, new PromotionPeriod(Now.AddDays(-10), Now.AddDays(-5)));

        var price = new PromotionPricing().PriceOf(product, [promotion], Now);

        price.Should().Be(1200m);
    }

    [Fact]
    public void Stopped_promotion_leaves_the_regular_price()
    {
        var product = CreateTour(1200m);
        var promotion = CreatePromotion(product, 25, new PromotionPeriod(Now.AddDays(-1), Now.AddDays(1)));
        promotion.Cancel(Now);

        var price = new PromotionPricing().PriceOf(product, [promotion], Now);

        price.Should().Be(1200m);
    }

    [Fact]
    public void Product_without_a_promotion_costs_its_regular_price()
    {
        var product = CreateTour(1200m);

        var price = new PromotionPricing().PriceOf(product, [], Now);

        price.Should().Be(1200m);
    }

    [Fact]
    public void Promotion_of_another_product_does_not_lower_the_price()
    {
        var product = CreateTour(1200m);
        var promotion = new Promotion(
            Owner,
            Guid.Parse("60000000-0000-0000-0000-000000000009"),
            25,
            new PromotionPeriod(Now.AddDays(-1), Now.AddDays(1)));

        var price = new PromotionPricing().PriceOf(product, [promotion], Now);

        price.Should().Be(1200m);
    }
}
