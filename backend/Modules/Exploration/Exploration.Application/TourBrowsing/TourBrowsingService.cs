using Exploration.Application.LocationSearches;
using Exploration.Application.Tours;
using Exploration.Domain.LocationSearches;
using Payment.Contracts;

namespace Exploration.Application.TourBrowsing;

public sealed class TourBrowsingService
{
    private readonly ILocationSearchRepository _locationSearchRepository;
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;

    public TourBrowsingService(
        ILocationSearchRepository locationSearchRepository,
        ITourReadRepository tourReadRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi)
    {
        _locationSearchRepository = locationSearchRepository;
        _tourReadRepository = tourReadRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
    }

    // The result count is computed here, with the same filtering as the published tour list,
    // so the record does not depend on what the client reports.
    public async Task RecordLocationSearchAsync(Guid userId, TourSearchDto search)
    {
        var area = new SearchArea(search.CenterLatitude, search.CenterLongitude, search.RadiusKm);
        var criteria = new SearchCriteria(
            search.Title, search.Difficulties, search.Transports, search.Tags,
            search.MinPrice, search.MaxPrice, search.MinLength, search.MaxLength);

        var offers = await _paymentApi.SearchProductsAsync(search.MinPrice, search.MaxPrice, ProductType.Tour);
        var tours = await _tourReadRepository.GetPublishedAsync(search, area, [.. offers.Select(offer => offer.EntityId)]);

        _locationSearchRepository.Add(new LocationSearch(userId, area, criteria, tours.Count));
        await _unitOfWork.SaveChangesAsync();
    }
}
