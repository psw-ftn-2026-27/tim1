using Exploration.Application.Tours;
using Exploration.Domain.LocationSearches;
using Payment.Contracts;
using Shared.Domain;

namespace Exploration.Application.TourBrowsing;

public sealed class TourBrowsingQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IPaymentApi _paymentApi;

    public TourBrowsingQueries(ITourReadRepository tourReadRepository, IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _paymentApi = paymentApi;
    }

    public async Task<PageResult<PricedTourDto>> GetPublishedAsync(TourSearchDto search, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var offers = await _paymentApi.SearchProductsAsync(search.MinPrice, search.MaxPrice, ProductType.Tour);
        var prices = offers.ToDictionary(offer => offer.EntityId, offer => offer.Price);

        var tours = await _tourReadRepository.GetPublishedAsync(search, ToArea(search), [.. prices.Keys]);

        var sorted = Sort(tours.Select(tour => ToPricedDto(tour, prices[tour.Tour.Id])), search.Sort);
        var items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PageResult<PricedTourDto>(items, tours.Count);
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
            tour.PublishedAt, tour.TransportTimes, tour.GroupSize, tour.Length, price, located.FirstKeypointLocation);
    }
}
