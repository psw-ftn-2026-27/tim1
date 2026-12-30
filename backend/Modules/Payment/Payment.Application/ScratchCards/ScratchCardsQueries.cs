using Payment.Application.ScratchRewards;
using Payment.Domain.ScratchCards;
using Payment.Domain.ScratchRewards;

namespace Payment.Application.ScratchCards;

public sealed class ScratchCardsQueries
{
    private readonly IScratchCardReadRepository _scratchCardReadRepository;
    private readonly IScratchRewardReadRepository _scratchRewardReadRepository;
    private readonly ScratchCalendar _scratchCalendar;

    public ScratchCardsQueries(
        IScratchCardReadRepository scratchCardReadRepository,
        IScratchRewardReadRepository scratchRewardReadRepository,
        ScratchCalendar scratchCalendar)
    {
        _scratchCardReadRepository = scratchCardReadRepository;
        _scratchRewardReadRepository = scratchRewardReadRepository;
        _scratchCalendar = scratchCalendar;
    }

    public async Task<ScratchCardDto> GetScratchCardAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var today = _scratchCalendar.DateOf(now);
        var isScratchDay = _scratchCalendar.IsScratchDay(now);

        var coupon = await _scratchCardReadRepository.GetCouponOfDateAsync(userId, today)
            ?? await _scratchCardReadRepository.GetLatestValidCouponAsync(userId, now);
        var percents = isScratchDay
            ? await _scratchRewardReadRepository.GetAvailablePercentsAsync(userId, today)
            : [];
        var teaser = ScratchTeaser.Of(percents);

        return new ScratchCardDto(
            isScratchDay,
            _scratchCalendar.NextScratchDate(now),
            teaser?.MaxPercent,
            teaser?.SamePercent ?? false,
            teaser is null ? null : _scratchCalendar.CouponExpiry(today),
            coupon);
    }
}
