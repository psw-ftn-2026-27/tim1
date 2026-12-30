using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.Tours;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.DeparturePlanning;

public sealed class DeparturePlanningQueries
{
    private readonly ITourRepository _tourRepository;
    private readonly IAvailabilityScheduleRepository _scheduleRepository;
    private readonly IPaymentApi _paymentApi;
    private readonly DeparturePlanner _planner;

    public DeparturePlanningQueries(
        ITourRepository tourRepository,
        IAvailabilityScheduleRepository scheduleRepository,
        IPaymentApi paymentApi,
        DeparturePlanner planner)
    {
        _tourRepository = tourRepository;
        _scheduleRepository = scheduleRepository;
        _paymentApi = paymentApi;
        _planner = planner;
    }

    // The simulation needs both aggregates, so this read loads them instead of projecting.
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
            new TourAreaDto(new CoordinateDto(area.Center.Latitude, area.Center.Longitude), area.RadiusMeters));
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
