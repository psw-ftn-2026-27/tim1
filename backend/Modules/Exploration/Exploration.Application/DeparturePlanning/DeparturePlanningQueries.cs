using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.TourBookings;
using Exploration.Application.Tours;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using Hospitality.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.DeparturePlanning;

public sealed class DeparturePlanningQueries
{
    private readonly ITourRepository _tourRepository;
    private readonly IAvailabilityScheduleRepository _scheduleRepository;
    private readonly ITourBookingRepository _bookingRepository;
    private readonly IPaymentApi _paymentApi;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly DeparturePlanner _planner;
    private readonly TourBookingPlanner _bookingPlanner;

    public DeparturePlanningQueries(
        ITourRepository tourRepository,
        IAvailabilityScheduleRepository scheduleRepository,
        ITourBookingRepository bookingRepository,
        IPaymentApi paymentApi,
        IHospitalityApi hospitalityApi,
        DeparturePlanner planner,
        TourBookingPlanner bookingPlanner)
    {
        _tourRepository = tourRepository;
        _scheduleRepository = scheduleRepository;
        _bookingRepository = bookingRepository;
        _paymentApi = paymentApi;
        _hospitalityApi = hospitalityApi;
        _planner = planner;
        _bookingPlanner = bookingPlanner;
    }

    // The simulation needs the aggregates, so this read loads them instead of projecting. The room
    // in the venues counts the bookings of the day, and the suggestion may fall on the next day.
    public async Task<DeparturePlanDto> GetPlanAsync(Guid userId, Guid tourId, DeparturePlanRequestDto request)
    {
        var (date, departure) = (request.Date, request.Departure);
        var tour = await _tourRepository.GetByIdAsync(tourId);
        var hasPurchased = await _paymentApi.HasPurchasedAsync(userId, ProductType.Tour, tourId);
        if (tour is null || !tour.CanBePreviewedBy(userId, hasPurchased))
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        var schedule = await _scheduleRepository.GetByTourIdAsync(tourId);

        var chosen = _planner.ChooseTransport(tour, request.Transport);
        var plan = _planner.Plan(tour, schedule, chosen, date, departure);
        var window = _planner.FindWindow(tour, schedule, chosen, date);
        var nextFullDay = plan.SkippedCount > 0 ? _planner.FindNextFullDay(tour, schedule, chosen, date, departure) : null;
        var visibleNames = tour.KeypointsVisibleTo(userId, hasPurchased)
            .ToDictionary(visible => visible.Keypoint.Id, visible => visible.Keypoint.Name);
        var area = tour.GetArea()!;

        var venues = await GetLinkedVenuesAsync(tour);
        var facts = await GetVenueFactsAsync(venues);
        var bookings = await _bookingRepository.GetDepartingBetweenAsync(
            _bookingPlanner.ToUtc(date, TimeOnly.MinValue), _bookingPlanner.ToUtc(date.AddDays(2), TimeOnly.MinValue));
        var now = DateTime.UtcNow;
        var entries = _bookingPlanner.PlanVenueEntries(tour, schedule, chosen, date, departure, request.People ?? tour.GroupSize.Min, facts, bookings, now);
        var suggestion = request.People is not null && entries.Any(entry => !entry.HasRoom)
            ? _bookingPlanner.FindSuggestion(tour, schedule, chosen, date, departure, request.People.Value, facts, bookings, now)
            : null;

        return new DeparturePlanDto(
            tour.Id,
            tour.Name,
            date,
            departure,
            chosen,
            tour.TransportTimes.Where(time => time.LegSeconds is not null).Select(time => time.Transport).ToList(),
            plan.Stops.Select(stop => new PlannedStopDto(
                stop.Position,
                visibleNames.GetValueOrDefault(stop.KeypointId),
                stop.ArrivalMinute,
                stop.WaitMinutes,
                stop.StayMinutes,
                stop.Status,
                OpenPeriods(schedule, stop.KeypointId, date))).ToList(),
            plan.FinishMinute,
            plan.TotalWaitMinutes,
            plan.SkippedCount,
            window is null ? null : new DepartureWindowDto(window.From, window.To),
            nextFullDay,
            new TourAreaDto(new CoordinateDto(area.Center.Latitude, area.Center.Longitude), area.RadiusMeters),
            entries.Select(entry => new VenueStopDto(
                plan.Stops.First(stop => stop.KeypointId == entry.KeypointId).Position,
                venues.First(venue => venue.Id == entry.VenueId).Name,
                entry.EntryMinute,
                request.People is null ? null : entry.HasRoom)).ToList(),
            suggestion is null ? null : new SuggestedDepartureDto(suggestion.Date, suggestion.Departure),
            hasPurchased);
    }

    private async Task<List<VenueInfoDto>> GetLinkedVenuesAsync(Tour tour)
    {
        var venueIds = tour.Keypoints
            .Where(keypoint => keypoint.VenueId is not null)
            .Select(keypoint => keypoint.VenueId!.Value)
            .Distinct()
            .ToList();
        return venueIds.Count == 0 ? [] : await _hospitalityApi.GetVenuesAsync(venueIds);
    }

    // Premium belongs to the venue's owner, so Payment is asked about the owner Hospitality names.
    private async Task<List<VenueFacts>> GetVenueFactsAsync(List<VenueInfoDto> venues)
    {
        var facts = new List<VenueFacts>();
        foreach (var venue in venues)
        {
            facts.Add(new VenueFacts(venue.Id, venue.HourlyCapacity, await _paymentApi.IsPremiumAsync(venue.OwnerId)));
        }
        return facts;
    }

    private static List<OpenPeriodDto> OpenPeriods(AvailabilitySchedule? schedule, Guid keypointId, DateOnly date)
    {
        if (schedule is null)
        {
            return [new OpenPeriodDto(TimeOnly.MinValue, TimeOnly.MaxValue)];
        }
        return schedule.OpeningOn(keypointId, date).Select(interval => new OpenPeriodDto(interval.From, interval.To)).ToList();
    }
}
