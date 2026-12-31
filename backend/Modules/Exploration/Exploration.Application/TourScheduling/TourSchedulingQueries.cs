using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.TourBookings;
using Exploration.Application.Tours;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using Hospitality.Contracts;
using Payment.Contracts;

namespace Exploration.Application.TourScheduling;

public sealed class TourSchedulingQueries
{
    private readonly ITourBookingRepository _bookingRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IAvailabilityScheduleRepository _scheduleRepository;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly IPaymentApi _paymentApi;
    private readonly TourBookingPlanner _bookingPlanner;

    public TourSchedulingQueries(
        ITourBookingRepository bookingRepository,
        ITourRepository tourRepository,
        IAvailabilityScheduleRepository scheduleRepository,
        IHospitalityApi hospitalityApi,
        IPaymentApi paymentApi,
        TourBookingPlanner bookingPlanner)
    {
        _bookingRepository = bookingRepository;
        _tourRepository = tourRepository;
        _scheduleRepository = scheduleRepository;
        _hospitalityApi = hospitalityApi;
        _paymentApi = paymentApi;
        _bookingPlanner = bookingPlanner;
    }

    // The state of a notice, whether a booking offers a suggestion and the suggestion itself are
    // derived by the domain, so this read loads the bookings instead of projecting. A tourist has
    // few bookings, so the list is not paged.
    public async Task<List<TourBookingDto>> GetMyBookingsAsync(Guid touristId)
    {
        var bookings = await _bookingRepository.GetByTouristAsync(touristId);
        var tours = (await _tourRepository.GetByIdsAsync(bookings.Select(booking => booking.TourId).Distinct().ToList()))
            .ToDictionary(tour => tour.Id);
        var venueIds = tours.Values
            .SelectMany(tour => tour.Keypoints)
            .Where(keypoint => keypoint.VenueId is not null)
            .Select(keypoint => keypoint.VenueId!.Value)
            .Concat(bookings.SelectMany(booking => booking.Notices).Select(notice => notice.VenueId))
            .Distinct()
            .ToList();
        var venues = venueIds.Count == 0 ? [] : await _hospitalityApi.GetVenuesAsync(venueIds);
        var now = DateTime.UtcNow;

        var result = new List<TourBookingDto>();
        foreach (var booking in bookings.Where(booking => tours.ContainsKey(booking.TourId)).OrderByDescending(booking => booking.Departure))
        {
            var tour = tours[booking.TourId];
            var offersSuggestion = booking.OffersSuggestion(now);
            result.Add(new TourBookingDto(
                booking.Id,
                tour.Id,
                tour.Name,
                booking.Departure,
                booking.Transport,
                booking.People,
                booking.Notices.Select(notice => new VenueNoticeDto(
                    notice.VenueId,
                    venues.FirstOrDefault(venue => venue.Id == notice.VenueId)?.Name,
                    notice.EntryAt,
                    booking.NoticeStatusAt(notice, now))).ToList(),
                offersSuggestion,
                offersSuggestion ? await FindSuggestionAsync(booking, tour, venues, now) : null));
        }
        return result;
    }

    private async Task<SuggestedDepartureDto?> FindSuggestionAsync(TourBooking booking, Tour tour, List<VenueInfoDto> venues, DateTime now)
    {
        var schedule = await _scheduleRepository.GetByTourIdAsync(tour.Id);
        var facts = await GetVenueFactsAsync(tour, venues);
        var date = _bookingPlanner.DateOf(booking.Departure);
        var bookings = await _bookingRepository.GetDepartingBetweenAsync(
            _bookingPlanner.ToUtc(date, TimeOnly.MinValue), _bookingPlanner.ToUtc(date.AddDays(2), TimeOnly.MinValue));

        var suggestion = _bookingPlanner.FindSuggestion(
            tour, schedule, booking.Transport, date, _bookingPlanner.TimeOf(booking.Departure), booking.People, facts, bookings, now);
        return suggestion is null ? null : new SuggestedDepartureDto(suggestion.Date, suggestion.Departure);
    }

    // Premium belongs to the venue's owner, so Payment is asked about the owner Hospitality names.
    private async Task<List<VenueFacts>> GetVenueFactsAsync(Tour tour, List<VenueInfoDto> venues)
    {
        var facts = new List<VenueFacts>();
        foreach (var venue in venues.Where(venue => tour.Keypoints.Any(keypoint => keypoint.VenueId == venue.Id)))
        {
            facts.Add(new VenueFacts(venue.Id, venue.HourlyCapacity, await _paymentApi.IsPremiumAsync(venue.OwnerId)));
        }
        return facts;
    }
}
