using FluentAssertions;
using Payment.Domain.Promotions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Promotions;

public class PromotionPeriodTests
{
    private static readonly DateTime Now = DateTime.UtcNow;

    [Fact]
    public void Period_that_ends_before_it_starts_is_refused()
    {
        var making = () => new PromotionPeriod(Now.AddDays(5), Now.AddDays(3));

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_that_ends_when_it_starts_is_refused()
    {
        var making = () => new PromotionPeriod(Now.AddDays(5), Now.AddDays(5));

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_holds_the_moment_it_starts_and_the_moment_it_ends()
    {
        var period = new PromotionPeriod(Now.AddDays(1), Now.AddDays(3));

        period.Contains(Now.AddDays(1)).Should().BeTrue();
        period.Contains(Now.AddDays(3)).Should().BeTrue();
        period.Contains(Now.AddDays(2)).Should().BeTrue();
    }

    [Fact]
    public void Period_holds_no_moment_before_it_starts_or_after_it_ends()
    {
        var period = new PromotionPeriod(Now.AddDays(1), Now.AddDays(3));

        period.Contains(Now).Should().BeFalse();
        period.Contains(Now.AddDays(4)).Should().BeFalse();
    }

    [Fact]
    public void Periods_that_touch_at_one_moment_overlap()
    {
        var period = new PromotionPeriod(Now.AddDays(1), Now.AddDays(3));
        var touching = new PromotionPeriod(Now.AddDays(3), Now.AddDays(5));

        period.Overlaps(touching).Should().BeTrue();
        touching.Overlaps(period).Should().BeTrue();
    }

    [Fact]
    public void Periods_that_share_no_moment_do_not_overlap()
    {
        var period = new PromotionPeriod(Now.AddDays(1), Now.AddDays(3));
        var later = new PromotionPeriod(Now.AddDays(4), Now.AddDays(5));

        period.Overlaps(later).Should().BeFalse();
        later.Overlaps(period).Should().BeFalse();
    }
}
