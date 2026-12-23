using FluentAssertions;
using Payment.Domain.Promotions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Promotions;

public class PromotionTests
{
    private static readonly DateTime Now = DateTime.UtcNow;
    private static readonly Guid Owner = WellKnownUsers.Explorer;
    private static readonly Guid Product = Guid.Parse("60000000-0000-0000-0000-000000000001");

    private static Promotion CreateRunningPromotion()
    {
        return new Promotion(Owner, Product, 20, new PromotionPeriod(Now.AddDays(-1), Now.AddDays(1)));
    }

    private static Promotion CreatePastPromotion()
    {
        return new Promotion(
            Owner, Product, 20, new PromotionPeriod(Now.AddDays(-10), Now.AddDays(-5)), Now.AddDays(-11));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(101)]
    public void Discount_outside_one_to_a_hundred_percent_is_refused(int percent)
    {
        var making = () => new Promotion(Owner, Product, percent, new PromotionPeriod(Now, Now.AddDays(7)));

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Promotion_that_ends_in_the_past_is_refused()
    {
        var making = () => new Promotion(
            Owner, Product, 20, new PromotionPeriod(Now.AddDays(-7), Now.AddDays(-1)));

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Promotion_may_start_in_the_past_as_long_as_it_ends_in_the_future()
    {
        var promotion = CreateRunningPromotion();

        promotion.Period.StartsAt.Should().Be(Now.AddDays(-1));
        promotion.Period.EndsAt.Should().Be(Now.AddDays(1));
    }

    [Fact]
    public void Promotion_is_scheduled_before_it_starts_running_inside_its_period_and_past_after_it()
    {
        var promotion = new Promotion(Owner, Product, 20, new PromotionPeriod(Now.AddDays(1), Now.AddDays(3)));

        promotion.StatusAt(Now).Should().Be(PromotionStatus.Scheduled);
        promotion.StatusAt(Now.AddDays(2)).Should().Be(PromotionStatus.Running);
        promotion.StatusAt(Now.AddDays(4)).Should().Be(PromotionStatus.Past);
    }

    [Fact]
    public void Stopped_promotion_is_stopped_whenever_it_is_asked_about()
    {
        var promotion = CreateRunningPromotion();

        promotion.Cancel(Now);

        promotion.CancelledAt.Should().Be(Now);
        promotion.StatusAt(Now).Should().Be(PromotionStatus.Cancelled);
        promotion.StatusAt(Now.AddDays(2)).Should().Be(PromotionStatus.Cancelled);
    }

    [Fact]
    public void Scheduled_promotion_can_still_be_stopped()
    {
        var promotion = new Promotion(Owner, Product, 20, new PromotionPeriod(Now.AddDays(1), Now.AddDays(3)));

        promotion.Cancel(Now);

        promotion.StatusAt(Now).Should().Be(PromotionStatus.Cancelled);
    }

    [Fact]
    public void Promotion_that_is_over_cannot_be_stopped()
    {
        var promotion = CreatePastPromotion();

        var stopping = () => promotion.Cancel(Now);

        stopping.Should().Throw<DomainException>();
        promotion.CancelledAt.Should().BeNull();
    }

    [Fact]
    public void Promotion_that_is_already_stopped_cannot_be_stopped_again()
    {
        var promotion = CreateRunningPromotion();
        promotion.Cancel(Now);

        var stopping = () => promotion.Cancel(Now.AddHours(1));

        stopping.Should().Throw<DomainException>();
        promotion.CancelledAt.Should().Be(Now);
    }

    [Fact]
    public void Changed_promotion_offers_the_new_discount_over_the_new_period()
    {
        var promotion = CreateRunningPromotion();
        var period = new PromotionPeriod(Now.AddDays(2), Now.AddDays(4));

        promotion.Change(35, period);

        promotion.Percent.Should().Be(35);
        promotion.Period.Should().Be(period);
        promotion.ProductId.Should().Be(Product);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Change_to_a_discount_outside_one_to_a_hundred_percent_is_refused(int percent)
    {
        var promotion = CreateRunningPromotion();

        var changing = () => promotion.Change(percent, new PromotionPeriod(Now.AddDays(2), Now.AddDays(4)));

        changing.Should().Throw<DomainException>();
        promotion.Percent.Should().Be(20);
    }

    [Fact]
    public void Change_to_a_period_that_ends_in_the_past_is_refused()
    {
        var promotion = CreateRunningPromotion();

        var changing = () => promotion.Change(35, new PromotionPeriod(Now.AddDays(-7), Now.AddDays(-1)));

        changing.Should().Throw<DomainException>();
        promotion.Percent.Should().Be(20);
        promotion.Period.EndsAt.Should().Be(Now.AddDays(1));
    }

    [Fact]
    public void Stopped_promotion_is_not_changed()
    {
        var promotion = CreateRunningPromotion();
        promotion.Cancel(Now);

        var changing = () => promotion.Change(35, new PromotionPeriod(Now.AddDays(2), Now.AddDays(5)));

        changing.Should().Throw<DomainException>();
        promotion.Percent.Should().Be(20);
    }

    [Fact]
    public void Promotion_that_is_over_is_not_changed()
    {
        var promotion = CreatePastPromotion();

        var changing = () => promotion.Change(35, new PromotionPeriod(Now.AddDays(2), Now.AddDays(5)));

        changing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Promotion_shares_a_moment_with_a_period_that_touches_its_own()
    {
        var promotion = CreateRunningPromotion();

        promotion.Overlaps(new PromotionPeriod(Now.AddDays(1), Now.AddDays(3))).Should().BeTrue();
        promotion.Overlaps(new PromotionPeriod(Now.AddDays(2), Now.AddDays(3))).Should().BeFalse();
    }
}
