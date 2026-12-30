namespace Payment.Domain.ScratchRewards;

/// <summary>
/// The one place a moment becomes a date. Scratch days are counted by the calendar in Serbia,
/// which may already be on the next day while UTC is not.
/// </summary>
public sealed class ScratchCalendar
{
    private static readonly TimeZoneInfo SerbianTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    private readonly DayOfWeek _scratchDay;

    public ScratchCalendar(DayOfWeek scratchDay)
    {
        _scratchDay = scratchDay;
    }

    /// <summary>The date in Serbia at the given moment in UTC.</summary>
    public DateOnly DateOf(DateTime utcNow)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, SerbianTime));
    }

    public bool IsScratchDay(DateTime utcNow)
    {
        return DateOf(utcNow).DayOfWeek == _scratchDay;
    }

    /// <summary>
    /// The last second, in UTC, of the third day after the scratch day, counted by the calendar in
    /// Serbia. A coupon is still valid at the very moment it expires, so this is not midnight.
    /// </summary>
    public DateTime CouponExpiry(DateOnly scratchDate)
    {
        var lastSecond = scratchDate.AddDays(3).ToDateTime(new TimeOnly(23, 59, 59));

        return TimeZoneInfo.ConvertTimeToUtc(lastSecond, SerbianTime);
    }

    /// <summary>The first scratch day that has not started yet, so never the day of the moment itself.</summary>
    public DateOnly NextScratchDate(DateTime utcNow)
    {
        var today = DateOf(utcNow);
        var daysAhead = ((int)_scratchDay - (int)today.DayOfWeek + 7) % 7;

        return today.AddDays(daysAhead == 0 ? 7 : daysAhead);
    }
}
