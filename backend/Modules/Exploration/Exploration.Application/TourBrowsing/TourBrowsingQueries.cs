using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.Images;
using Exploration.Application.Tours;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.LocationSearches;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourBrowsing;

public sealed class TourBrowsingQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IPaymentApi _paymentApi;
    private readonly IAvailabilityScheduleRepository _scheduleRepository;
    private readonly DeparturePlanner _planner;

    public TourBrowsingQueries(
        ITourReadRepository tourReadRepository,
        ITourRepository tourRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage,
        IPaymentApi paymentApi,
        IAvailabilityScheduleRepository scheduleRepository,
        DeparturePlanner planner)
    {
        _scheduleRepository = scheduleRepository;
        _planner = planner;
        _tourReadRepository = tourReadRepository;
        _tourRepository = tourRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
        _paymentApi = paymentApi;
    }

    // Who sees what is decided by the tour, so this read loads the aggregate instead of projecting.
    public async Task<TourPreviewDto> GetTourPreviewAsync(Guid userId, Guid tourId)
    {
        var (tour, hasPurchased) = await LoadPreviewableTourAsync(userId, tourId);

        var keypoints = tour.KeypointsVisibleTo(userId, hasPurchased)
            .Select(visible => new KeypointPreviewDto(
                visible.Keypoint.Id,
                visible.Keypoint.Name,
                visible.Keypoint.Description,
                visible.Keypoint.ImageId,
                new CoordinateDto(visible.Keypoint.Location.Latitude, visible.Keypoint.Location.Longitude),
                visible.Position,
                tour.CanSeeSecrets(userId) ? visible.Keypoint.Secret : null))
            .ToList();

        return new TourPreviewDto(
            ToDto(tour),
            await GetPriceAsync(tour),
            tour.AuthorId == userId,
            hasPurchased,
            tour.Keypoints.Count,
            keypoints);
    }

    public async Task<ImageContentDto> GetKeypointImageAsync(Guid userId, Guid tourId, Guid keypointId)
    {
        var (tour, hasPurchased) = await LoadPreviewableTourAsync(userId, tourId);

        var visible = tour.KeypointsVisibleTo(userId, hasPurchased).FirstOrDefault(candidate => candidate.Keypoint.Id == keypointId);
        if (visible is null)
        {
            throw new NotFoundException($"Keypoint {keypointId} does not exist.");
        }

        var storedFileName = await _imageReadRepository.GetStoredFileNameAsync(visible.Keypoint.ImageId);
        if (storedFileName is null)
        {
            throw new NotFoundException($"Image {visible.Keypoint.ImageId} does not exist.");
        }

        var content = await _imageStorage.ReadAsync(storedFileName);
        if (content is null)
        {
            throw new NotFoundException($"Image {visible.Keypoint.ImageId} does not exist.");
        }
        return content;
    }

    private async Task<(Tour Tour, bool HasPurchased)> LoadPreviewableTourAsync(Guid userId, Guid tourId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var hasPurchased = await _paymentApi.HasPurchasedAsync(userId, ProductType.Tour, tourId);
        if (!tour.CanBePreviewedBy(userId, hasPurchased))
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return (tour, hasPurchased);
    }

    // A draft is not registered in Payment, so it has no price yet.
    private async Task<decimal?> GetPriceAsync(Tour tour)
    {
        var offers = await _paymentApi.SearchProductsAsync(null, null, ProductType.Tour);
        return offers.FirstOrDefault(offer => offer.EntityId == tour.Id)?.Price;
    }

    private static TourDto ToDto(Tour tour)
    {
        return new TourDto(
            tour.Id, tour.AuthorId, tour.Name, tour.Description, tour.Difficulty, tour.Tags, tour.Status,
            tour.PublishedAt,
            tour.TransportTimes.Select(time => new TransportTimeDto(time.Transport, time.Minutes)).ToList(),
            new GroupSizeDto(tour.GroupSize.Min, tour.GroupSize.Max),
            tour.Length);
    }

    public async Task<PageResult<PricedTourDto>> GetPublishedAsync(TourSearchDto search, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var offers = await _paymentApi.SearchProductsAsync(search.MinPrice, search.MaxPrice, ProductType.Tour);
        var prices = offers.ToDictionary(offer => offer.EntityId, offer => offer.Price);

        var located = await _tourReadRepository.GetPublishedAsync(search, ToArea(search), [.. prices.Keys]);
        var tours = located.Select(tour => ToPricedDto(tour, prices[tour.Tour.Id])).ToList();

        // The visit time filters after the other filters and before paging, so the total matches the list.
        var slot = ToSlot(search);
        if (slot is not null)
        {
            var waits = await FindWaitsAsync([.. tours.Select(tour => tour.Id)], slot);
            tours = tours
                .Where(tour => waits.ContainsKey(tour.Id))
                .Select(tour => tour with { VisitWaitMinutes = waits[tour.Id] })
                .ToList();
        }

        var sorted = Sort(tours, search.Sort);
        var items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PageResult<PricedTourDto>(await AddSummariesAsync(items), tours.Count);
    }

    // The total wait of every tour that fits the slot; a tour that does not fit is left out.
    private async Task<Dictionary<Guid, int>> FindWaitsAsync(List<Guid> ids, VisitSlot slot)
    {
        var tours = await _tourRepository.GetByIdsAsync(ids);
        var schedules = (await _scheduleRepository.GetByTourIdsAsync(ids)).ToDictionary(schedule => schedule.TourId);

        var waits = new Dictionary<Guid, int>();
        foreach (var tour in tours)
        {
            var wait = _planner.WaitInSlot(tour, schedules.GetValueOrDefault(tour.Id), slot);
            if (wait is not null)
            {
                waits[tour.Id] = wait.Value;
            }
        }
        return waits;
    }

    // Like the area: no part of the visit time means no filter, and VisitSlot rejects an incomplete one.
    private static VisitSlot? ToSlot(TourSearchDto search)
    {
        if (search.VisitDate is null && search.VisitDeparture is null && search.VisitTransport is null)
        {
            return null;
        }
        return new VisitSlot(search.VisitDate, search.VisitDeparture, search.VisitTransport);
    }

    // The summary needs the simulation, so only the tours of the returned page load their aggregates.
    private async Task<List<PricedTourDto>> AddSummariesAsync(List<PricedTourDto> items)
    {
        var ids = items.Select(item => item.Id).ToList();
        var tours = (await _tourRepository.GetByIdsAsync(ids)).ToDictionary(tour => tour.Id);
        var schedules = (await _scheduleRepository.GetByTourIdsAsync(ids)).ToDictionary(schedule => schedule.TourId);
        var today = DateOnly.FromDateTime(DateTime.Now);

        return items
            .Select(item => item with { Summary = Summarize(tours[item.Id], schedules.GetValueOrDefault(item.Id), today) })
            .ToList();
    }

    private TourSummaryDto? Summarize(Tour tour, AvailabilitySchedule? schedule, DateOnly today)
    {
        var transport = _planner.DefaultTransport(tour);
        if (transport is null)
        {
            return null;
        }

        var bestDepartures = _planner.HasOpeningHours(tour, schedule)
            ? _planner.FindBestDepartures(tour, schedule, transport.Value, today)
                .Select(run => new WeekdayRunDto(run.FirstDay, run.LastDay, run.Window?.From, run.Window?.To))
                .ToList()
            : [];
        return new TourSummaryDto(transport.Value, _planner.EstimateMinutes(tour, schedule, transport.Value), bestDepartures);
    }

    private static IEnumerable<PricedTourDto> Sort(IEnumerable<PricedTourDto> tours, TourSortOrder sort)
    {
        return sort switch
        {
            TourSortOrder.DifficultyAscending => tours.OrderBy(tour => tour.Difficulty).ThenByDescending(tour => tour.PublishedAt),
            TourSortOrder.DifficultyDescending => tours.OrderByDescending(tour => tour.Difficulty).ThenByDescending(tour => tour.PublishedAt),
            TourSortOrder.PriceAscending => tours.OrderBy(tour => tour.Price).ThenByDescending(tour => tour.PublishedAt),
            TourSortOrder.PriceDescending => tours.OrderByDescending(tour => tour.Price).ThenByDescending(tour => tour.PublishedAt),
            _ => tours.OrderByDescending(tour => tour.PublishedAt)
        };
    }

    // Only a completely absent area means a search without location; any part of it goes
    // through SearchArea, which rejects an incomplete area or a radius that is not positive.
    private static SearchArea? ToArea(TourSearchDto search)
    {
        if (search.CenterLatitude is null && search.CenterLongitude is null && search.RadiusKm is null)
        {
            return null;
        }
        return new SearchArea(search.CenterLatitude, search.CenterLongitude, search.RadiusKm);
    }

    private static PricedTourDto ToPricedDto(LocatedTourDto located, decimal price)
    {
        var tour = located.Tour;
        return new PricedTourDto(
            tour.Id, tour.AuthorId, tour.Name, tour.Description, tour.Difficulty, tour.Tags, tour.Status,
            tour.PublishedAt, tour.TransportTimes, tour.GroupSize, tour.Length, price, located.FirstKeypointLocation, null, null);
    }
}
