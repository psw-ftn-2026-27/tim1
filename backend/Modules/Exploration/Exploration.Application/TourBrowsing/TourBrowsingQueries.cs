using Exploration.Application.Tours;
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

        var tours = await _tourReadRepository.GetPublishedAsync(search, [.. prices.Keys]);

        var sorted = Sort(tours.Select(tour => ToPricedDto(tour, prices[tour.Id])), search.Sort);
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

    private static PricedTourDto ToPricedDto(TourDto tour, decimal price)
    {
        return new PricedTourDto(
            tour.Id, tour.AuthorId, tour.Name, tour.Description, tour.Difficulty, tour.Tags, tour.Status,
            tour.PublishedAt, tour.TransportTimes, tour.GroupSize, tour.Length, price);
    }
}
