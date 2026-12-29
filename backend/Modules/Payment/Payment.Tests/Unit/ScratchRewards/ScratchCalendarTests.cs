using FluentAssertions;
using Payment.Domain.ScratchRewards;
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

    [Fact]
    public void Late_on_sunday_in_utc_is_already_monday_in_serbia()
    {
        var calendar = new ScratchCalendar(DayOfWeek.Monday);

        var date = calendar.NextScratchDate(new DateTime(2027, 1, 3, 23, 30, 0, DateTimeKind.Utc));

        date.Should().Be(Monday.AddDays(7));
    }
}
