using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.DemandAnalytics;

/// <summary>
/// The demand for an author's own tours. The read side counts the numbers, the domain derives
/// the conversion, the potential revenue and the assessment from them, and nothing is written.
/// The author sees only totals, never who added or bought a tour.
/// </summary>
public sealed class DemandAnalyticsQueries
{
    private const int ChartDays = 30;

    private readonly IProductReadRepository _productReadRepository;
    private readonly IPurchaseReadRepository _purchaseReadRepository;
    private readonly DemandAdvisor _demandAdvisor;

    public DemandAnalyticsQueries(
        IProductReadRepository productReadRepository,
        IPurchaseReadRepository purchaseReadRepository,
        DemandAdvisor demandAdvisor)
    {
        _productReadRepository = productReadRepository;
        _purchaseReadRepository = purchaseReadRepository;
        _demandAdvisor = demandAdvisor;
    }

    public async Task<List<TourDemandDto>> GetTourDemandsAsync(Guid ownerId)
    {
        var tours = await _productReadRepository.GetTourDemandsOfOwnerAsync(ownerId, DateTime.UtcNow);

        return tours
            .Select(tour =>
            {
                var demand = ToTourDemand(tour);
                return new TourDemandDto(
                    tour.TourId,
                    tour.Name,
                    tour.Waiting,
                    tour.EverAdded,
                    tour.PurchasedFromWishlist,
                    demand.Conversion(),
                    demand.PotentialRevenue());
            })
            .ToList();
    }

    /// <summary>
    /// The assessment of one tour of the author and its purchases per day over the last days,
    /// in UTC, with zero for a day without any. A tour of another author is not found, the same
    /// as one that does not exist.
    /// </summary>
    public async Task<TourDemandDetailsDto> GetTourDemandDetailsAsync(Guid ownerId, Guid tourId)
    {
        var now = DateTime.UtcNow;
        var tour = await _productReadRepository.GetTourDemandOfOwnerAsync(ownerId, tourId, now)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");

        var prices = await _productReadRepository.GetTourPricesAsync();
        var assessment = _demandAdvisor.Evaluate(ToTourDemand(tour), new CatalogPrices(prices), now);

        var firstDay = DateOnly.FromDateTime(now).AddDays(-(ChartDays - 1));
        var purchases = await _purchaseReadRepository.GetDailyPurchasesAsync(
            new ProductReference(ProductType.Tour, tourId),
            firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

        var chart = Enumerable.Range(0, ChartDays)
            .Select(offset => firstDay.AddDays(offset))
            .Select(day => new DailyPurchasesDto(
                day,
                purchases.FirstOrDefault(purchase => purchase.Day == day)?.Purchases ?? 0))
            .ToList();

        return new TourDemandDetailsDto(tour.Name, ToDto(assessment), chart);
    }

    private static TourDemand ToTourDemand(TourDemandCountsDto tour)
    {
        return new TourDemand(
            tour.Waiting,
            tour.EverAdded,
            tour.PurchasedFromWishlist,
            tour.SettledAdders,
            tour.SettledAddersPurchasedFromWishlist,
            tour.RecentPurchases,
            tour.EarlierPurchases,
            tour.AllPurchases,
            tour.Price,
            tour.ListedAt);
    }

    private static DemandAssessmentDto ToDto(DemandAssessment assessment)
    {
        return new DemandAssessmentDto(
            assessment.Kind,
            assessment.Suggestions
                .Select(suggestion => new SuggestionDto(
                    suggestion.Kind,
                    suggestion.Reason,
                    suggestion.Figures
                        .Select(figure => new DemandFigureDto(figure.Name, figure.Value))
                        .ToList()))
                .ToList(),
            assessment.MissingMinimums
                .Select(minimum => new MissingMinimumDto(minimum.What, minimum.Has, minimum.Needs))
                .ToList());
    }
}
