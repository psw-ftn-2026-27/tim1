using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.ScratchRewards;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.ScratchRewards;

public class ScratchCalendarTests
{
    /// <summary>4 January 2027 is a Monday, the scratch day of these tests.</summary>
    private static readonly DateOnly Monday = new(2027, 1, 4);

    private static DateTime UtcNoon(int day) => new(2027, 1, day, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(4, 7)]
    [InlineData(3, 0)]
    public void Next_scratch_date_is_never_the_day_that_has_already_started(int day, int daysAfterMonday)
    {
        var calendar = new ScratchCalendar(DayOfWeek.Monday);

        var date = calendar.NextScratchDate(UtcNoon(day));

        date.Should().Be(Monday.AddDays(daysAfterMonday));
    }

    /// <summary>In January Serbia is one hour ahead of UTC.</summary>
    [Theory]
    [InlineData(7, 22, 59, CouponStatus.Valid)]
    [InlineData(7, 23, 0, CouponStatus.Expired)]
    public void Coupon_of_a_monday_is_valid_until_the_end_of_thursday_in_serbia(
        int utcDay, int utcHour, int utcMinute, CouponStatus expected)
    {
        // 4 January 2100 is a Monday, far enough ahead for a coupon to still expire in the future.
        var calendar = new ScratchCalendar(DayOfWeek.Monday);
        var coupon = new Coupon(
            WellKnownUsers.Explorer, null, 20, calendar.CouponExpiry(new DateOnly(2100, 1, 4)));

        var status = coupon.StatusAt(new DateTime(2100, 1, utcDay, utcHour, utcMinute, 0, DateTimeKind.Utc));

        status.Should().Be(expected);
    }

    [Fact]
    public void Late_on_sunday_in_utc_is_already_monday_in_serbia()
    {
        var calendar = new ScratchCalendar(DayOfWeek.Monday);

        var date = calendar.NextScratchDate(new DateTime(2027, 1, 3, 23, 30, 0, DateTimeKind.Utc));

        date.Should().Be(Monday.AddDays(7));
    }
}
