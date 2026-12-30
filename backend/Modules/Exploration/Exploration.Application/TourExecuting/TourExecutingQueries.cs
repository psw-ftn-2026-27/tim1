using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecuting;

public sealed class TourExecutingQueries
{
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;

    public TourExecutingQueries(
        ITourExecutionReadRepository executionReadRepository,
        ITourExecutionRepository executionRepository,
        ITourReadRepository tourReadRepository,
        ITourRepository tourRepository,
        IPaymentApi paymentApi)
    {
        _executionReadRepository = executionReadRepository;
        _executionRepository = executionRepository;
        _tourReadRepository = tourReadRepository;
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
    }

    // The next keypoint (P7) and the visibility of a secret (P8) are derived by the session,
    // so this read loads the aggregates instead of projecting.
    public async Task<TourExecutionDto> GetSessionAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByIdAsync(executionId);
        if (execution is null || execution.TouristId != touristId)
        {
            throw new NotFoundException($"Tour execution {executionId} does not exist.");
        }
        var tour = await _tourRepository.GetByIdAsync(execution.TourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        }

        var keypoints = tour.Keypoints
            .Select(keypoint => new ExecutionKeypointDto(
                keypoint.Id,
                keypoint.Name,
                keypoint.Description,
                keypoint.ImageId,
                new CoordinateDto(keypoint.Location.Latitude, keypoint.Location.Longitude),
                execution.CanSeeSecret(keypoint.Id),
                execution.CanSeeSecret(keypoint.Id) ? keypoint.Secret : null))
            .ToList();

        return new TourExecutionDto(
            execution.Id,
            tour.Id,
            tour.Name,
            execution.Status,
            execution.EndedAt,
            execution.RequiredKeypointCountAtCompletion,
            new CoordinateDto(execution.StartPosition.Latitude, execution.StartPosition.Longitude),
            execution.NextKeypoint(tour.Keypoints)?.Id,
            keypoints);
    }

    public Task<PageResult<CompletedTourExecutionDto>> GetCompletedSessionsAsync(Guid touristId, int page, int pageSize)
        => _executionReadRepository.GetCompletedSessionsAsync(touristId, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));

    // Compromise until Payment offers a list of a user's purchases: one contract call per published tour.
    public async Task<List<PurchasedTourDto>> GetMyPurchasedToursAsync(Guid touristId)
    {
        var publishedIds = await _tourReadRepository.GetPublishedIdsAsync();

        var purchasedIds = new List<Guid>();
        foreach (var tourId in publishedIds)
        {
            if (await _paymentApi.HasPurchasedAsync(touristId, ProductType.Tour, tourId))
            {
                purchasedIds.Add(tourId);
            }
        }

        return await _executionReadRepository.GetPurchasedToursAsync(touristId, purchasedIds);
    }
}
