using Exploration.Application.TourBookings;
using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Application.UserPositioning;
using Exploration.Contracts;
using Exploration.Domain.TourBookings;
using Shared.Domain.Exceptions;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly UserPositioningQueries _positioningQueries;
    private readonly UserPositioningService _positioningService;
    private readonly ITourExecutionReadRepository _tourExecutions;
    private readonly ITourBookingRepository _bookingRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TourBookingPlanner _bookingPlanner;

    public ExplorationApi(
        UserPositioningQueries positioningQueries,
        UserPositioningService positioningService,
        ITourExecutionReadRepository tourExecutions,
        ITourBookingRepository bookingRepository,
        ITourRepository tourRepository,
        IUnitOfWork unitOfWork,
        TourBookingPlanner bookingPlanner)
    {
        _positioningQueries = positioningQueries;
        _positioningService = positioningService;
        _tourExecutions = tourExecutions;
        _bookingRepository = bookingRepository;
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
        _bookingPlanner = bookingPlanner;
    }

    public Task SaveCurrentPositionAsync(Guid userId, double? latitude, double? longitude)
        => _positioningService.SaveCurrentPositionAsync(userId, new SaveCurrentPositionDto(latitude, longitude));

    public async Task<UserPositionDto?> GetCurrentPositionAsync(Guid userId)
    {
        var position = await _positioningQueries.GetMyCurrentPositionAsync(userId);
        return position is null ? null : new UserPositionDto(position.Latitude, position.Longitude, position.UpdatedAt);
    }

    public Task<CompletedTourSessionDto?> GetCompletedTourSessionAsync(Guid userId, Guid sessionId)
        => _tourExecutions.GetCompletedTourSessionAsync(userId, sessionId);

    // The state of a notice, whether it occupies places and whether the venue can still decide are
    // derived by the domain, so this read loads the bookings. A group enters a venue after its
    // departure, at the latest on the next day, so the bookings that depart from the start of the
    // previous day are enough; the notices are stored as JSON and are filtered here.
    public async Task<List<VenueDayNoticeDto>> GetVenueNoticesAsync(Guid venueId, DateOnly localDay)
    {
        var dayStart = _bookingPlanner.ToUtc(localDay, TimeOnly.MinValue);
        var dayEnd = _bookingPlanner.ToUtc(localDay.AddDays(1), TimeOnly.MinValue);
        var bookings = await _bookingRepository.GetDepartingBetweenAsync(_bookingPlanner.ToUtc(localDay.AddDays(-1), TimeOnly.MinValue), dayEnd);
        var tours = (await _tourRepository.GetByIdsAsync(bookings.Select(booking => booking.TourId).Distinct().ToList()))
            .ToDictionary(tour => tour.Id);
        var now = DateTime.UtcNow;

        var result = new List<(DateTime EntryAt, VenueDayNoticeDto Notice)>();
        foreach (var booking in bookings.Where(booking => tours.ContainsKey(booking.TourId)))
        {
            foreach (var notice in booking.Notices.Where(notice => notice.VenueId == venueId && notice.EntryAt >= dayStart && notice.EntryAt < dayEnd))
            {
                result.Add((notice.EntryAt, new VenueDayNoticeDto(
                    notice.Id,
                    tours[booking.TourId].Name,
                    _bookingPlanner.TimeOf(notice.EntryAt),
                    booking.People,
                    ToContract(booking.NoticeStatusAt(notice, now)),
                    booking.NoticeOccupiesAt(notice, now),
                    booking.CanBeDecided(notice, now))));
            }
        }
        return result.OrderBy(entry => entry.EntryAt).Select(entry => entry.Notice).ToList();
    }

    public async Task ConfirmVenueNoticeAsync(Guid noticeId, Guid venueId)
    {
        var booking = await GetBookingWithNoticeAsync(noticeId);

        booking.ConfirmNotice(noticeId, venueId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RejectVenueNoticeAsync(Guid noticeId, Guid venueId)
    {
        var booking = await GetBookingWithNoticeAsync(noticeId);

        booking.RejectNotice(noticeId, venueId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourBooking> GetBookingWithNoticeAsync(Guid noticeId)
    {
        return await _bookingRepository.GetByNoticeIdAsync(noticeId)
            ?? throw new NotFoundException($"Notice {noticeId} does not exist.");
    }

    private static VenueNoticeStatus ToContract(NoticeStatus status)
    {
        return status switch
        {
            NoticeStatus.Pending => VenueNoticeStatus.Pending,
            NoticeStatus.Confirmed => VenueNoticeStatus.Confirmed,
            NoticeStatus.Rejected => VenueNoticeStatus.Rejected,
            NoticeStatus.Cancelled => VenueNoticeStatus.Cancelled,
            _ => VenueNoticeStatus.Expired
        };
    }
}
