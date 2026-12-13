using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Promotions;

/// <summary>
/// The service is handed the unfinished promotions of the product, which is the set P2 compares
/// against; a promotion that is over or stopped is never among them, so a period that overlaps
/// only such a promotion is scheduled.
/// </summary>
public class PromotionSchedulingTests
{
    private static readonly DateTime Now = DateTime.UtcNow;
    private static readonly Guid Owner = WellKnownUsers.Explorer;
    private static readonly Guid AnotherOwner = WellKnownUsers.SecondExplorer;

    private static readonly ProductReference FortressTour =
        new(ProductType.Tour, Guid.Parse("60000000-0000-0000-0000-000000000001"));

    private static Product CreateOwnedProduct() =>
        new(FortressTour, "Walk around the Petrovaradin fortress", 1200m, Owner);

    private static Promotion CreateScheduledPromotion(Product product) =>
        new(Owner, product.Id, 20, new PromotionPeriod(Now.AddDays(10), Now.AddDays(20)));

    [Fact]
    public void Promotion_over_a_product_of_another_owner_is_not_scheduled()
    {
        var product = CreateOwnedProduct();

        var scheduling = () => new PromotionScheduling().Schedule(
            AnotherOwner, product, [], 20, new PromotionPeriod(Now.AddDays(1), Now.AddDays(3)));

        scheduling.Should().Throw<DomainException>();
    }

    [Fact]
    public void Promotion_that_overlaps_no_promotion_of_the_product_is_scheduled()
    {
        var product = CreateOwnedProduct();
        var existing = CreateScheduledPromotion(product);

        var promotion = new PromotionScheduling().Schedule(
            Owner, product, [existing], 30, new PromotionPeriod(Now.AddDays(1), Now.AddDays(3)));

        promotion.OwnerId.Should().Be(Owner);
        promotion.ProductId.Should().Be(product.Id);
        promotion.Percent.Should().Be(30);
        promotion.StatusAt(Now).Should().Be(PromotionStatus.Scheduled);
    }

    [Fact]
    public void Promotion_that_overlaps_a_promotion_of_the_product_is_not_scheduled()
    {
        var product = CreateOwnedProduct();
        var existing = CreateScheduledPromotion(product);

        var scheduling = () => new PromotionScheduling().Schedule(
            Owner, product, [existing], 30, new PromotionPeriod(Now.AddDays(15), Now.AddDays(25)));

        scheduling.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changed_promotion_is_not_compared_with_itself()
    {
        var product = CreateOwnedProduct();
        var promotion = CreateScheduledPromotion(product);

        new PromotionScheduling().Change(
            promotion, [promotion], 40, new PromotionPeriod(Now.AddDays(11), Now.AddDays(15)));

        promotion.Percent.Should().Be(40);
        promotion.Period.StartsAt.Should().Be(Now.AddDays(11));
    }

    [Fact]
    public void Changed_promotion_that_overlaps_another_promotion_of_the_product_is_refused()
    {
        var product = CreateOwnedProduct();
        var promotion = CreateScheduledPromotion(product);
        var other = new Promotion(Owner, product.Id, 10, new PromotionPeriod(Now.AddDays(1), Now.AddDays(3)));

        var changing = () => new PromotionScheduling().Change(
            promotion, [promotion, other], 40, new PromotionPeriod(Now.AddDays(2), Now.AddDays(5)));

        changing.Should().Throw<DomainException>();
        promotion.Percent.Should().Be(20);
    }
}
