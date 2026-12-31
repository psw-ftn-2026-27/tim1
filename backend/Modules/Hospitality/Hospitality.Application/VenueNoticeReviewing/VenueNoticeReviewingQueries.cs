using Exploration.Contracts;
using Hospitality.Application.Venues;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.VenueNoticeReviewing;

public sealed class VenueNoticeReviewingQueries
{
    private readonly IVenueReadRepository _venueReadRepository;
    private readonly IExplorationApi _explorationApi;

    public VenueNoticeReviewingQueries(IVenueReadRepository venueReadRepository, IExplorationApi explorationApi)
    {
        _venueReadRepository = venueReadRepository;
        _explorationApi = explorationApi;
    }

    // Which notices occupy places is decided by Exploration (P3); the hour only adds them up.
    public async Task<VenueNoticesDayDto> GetNoticesAsync(Guid ownerId, DateOnly day)
    {
        var venue = await _venueReadRepository.GetByOwnerAsync(ownerId)
            ?? throw new NotFoundException("You have no venue.");
        var notices = await _explorationApi.GetVenueNoticesAsync(venue.Id, day);

        var hours = notices
            .GroupBy(notice => notice.EntryTime.Hour)
            .OrderBy(hour => hour.Key)
            .Select(hour => new VenueNoticeHourDto(
                hour.Key,
                hour.Where(notice => notice.OccupiesPlaces).Sum(notice => notice.People),
                hour.Select(ToDto).ToList()))
            .ToList();
        return new VenueNoticesDayDto(day, venue.HourlyCapacity, hours);
    }

    private static VenueNoticeDto ToDto(VenueDayNoticeDto notice)
    {
        return new VenueNoticeDto(notice.NoticeId, notice.TourName, notice.EntryTime, notice.People, ToStatus(notice.Status), notice.CanBeDecided);
    }

    private static NoticeStatus ToStatus(VenueNoticeStatus status)
    {
        return status switch
        {
            VenueNoticeStatus.Pending => NoticeStatus.Pending,
            VenueNoticeStatus.Confirmed => NoticeStatus.Confirmed,
            VenueNoticeStatus.Rejected => NoticeStatus.Rejected,
            VenueNoticeStatus.Cancelled => NoticeStatus.Cancelled,
            _ => NoticeStatus.Expired
        };
    }
}
