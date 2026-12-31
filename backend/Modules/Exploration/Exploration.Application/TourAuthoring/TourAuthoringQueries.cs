using Exploration.Application.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourAuthoring;

public sealed class TourAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;

    public TourAuthoringQueries(
        ITourReadRepository tourReadRepository,
        ITourRepository tourRepository,
        IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
    }

    public Task<List<TourDto>> GetByAuthorAsync(Guid authorId)
    {
        return _tourReadRepository.GetByAuthorAsync(authorId);
    }

    public async Task<TourDto> GetByIdAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourReadRepository.GetByIdAsync(tourId, authorId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }

    // The tour decides, so this read loads the aggregate instead of projecting.
    public async Task<bool> AllowsRemovalAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour.AllowsRemoval(await _paymentApi.HasAnyPurchaseAsync(ProductType.Tour, tourId));
    }
}
