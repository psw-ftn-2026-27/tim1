using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.LegStoryAuthoring;

public sealed class LegStoryAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;

    public LegStoryAuthoringService(
        ITourRepository tourRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi)
    {
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
    }

    // The keypoint is the one the leg leads to.
    public async Task SetLegStoryAsync(Guid tourId, Guid authorId, Guid keypointId, SetLegStoryDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.SetLegStory(keypointId, dto.Story);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveLegStoryAsync(Guid tourId, Guid authorId, Guid keypointId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var hasBuyers = await _paymentApi.HasAnyPurchaseAsync(ProductType.Tour, tourId);

        tour.RemoveLegStory(keypointId, hasBuyers);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
