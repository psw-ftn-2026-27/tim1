using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecuting;

public sealed class TourExecutingQueries
{
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;

    public TourExecutingQueries(
        ITourExecutionReadRepository executionReadRepository,
        ITourExecutionRepository executionRepository,
        ITourRepository tourRepository,
        IPaymentApi paymentApi)
    {
        _executionReadRepository = executionReadRepository;
        _executionRepository = executionRepository;
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
    }

    // The next keypoint and what the tourist may see (secrets, leg stories, storypoints) are derived
    // by the session, so this read loads the aggregates instead of projecting.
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
                execution.CanSeeSecret(keypoint.Id) ? keypoint.Secret : null,
                execution.CanReadLegStory(keypoint.Id) ? keypoint.LegStory : null))
            .ToList();

        // Join keeps the order of discovery.
        var discoveredStorypoints = execution.DiscoveredStorypoints
            .Join(
                tour.Storypoints,
                discovered => discovered.StorypointId,
                storypoint => storypoint.Id,
                (_, storypoint) => ToDiscoveredDto(storypoint))
            .ToList();
        var earlierStorypoints = await GetEarlierStorypointsAsync(execution, tour);
        var undiscoveredStorypointLocations = tour.Storypoints
            .Where(storypoint => !execution.HasDiscovered(storypoint.Id)
                && execution.CanSeeStorypoint(storypoint, tour.Keypoints)
                && earlierStorypoints.All(earlier => earlier.Id != storypoint.Id))
            .Select(storypoint => new CoordinateDto(storypoint.Location.Latitude, storypoint.Location.Longitude))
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
            keypoints,
            discoveredStorypoints,
            earlierStorypoints,
            undiscoveredStorypointLocations);
    }

    // The tourist already knows these places, so a new walk may show them. An ended session is only
    // read, so it has none.
    private async Task<List<DiscoveredStorypointDto>> GetEarlierStorypointsAsync(TourExecution execution, Tour tour)
    {
        if (execution.Status != TourExecutionStatus.Active)
        {
            return [];
        }

        var endedExecutions = await GetEndedExecutionsAsync(execution.TouristId, execution.TourId);
        return DiscoveredIds(endedExecutions)
            .Where(id => !execution.HasDiscovered(id))
            .Join(tour.Storypoints, id => id, storypoint => storypoint.Id, (_, storypoint) => ToDiscoveredDto(storypoint))
            .ToList();
    }

    // Everything the tourist had found on the tour by the end of the session: in it and in those that
    // ended before it. The sessions decide which stories belong to the collection, and their current
    // names and texts are on the tour, so this read loads the aggregates too.
    public async Task<StoryCollectionDto> GetStoryCollectionAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByIdAsync(executionId);
        if (execution is null || execution.TouristId != touristId || !execution.HasStoryCollection())
        {
            throw new NotFoundException($"Story collection of tour execution {executionId} does not exist.");
        }
        var tour = await _tourRepository.GetByIdAsync(execution.TourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        }

        var executions = (await GetEndedExecutionsAsync(touristId, execution.TourId))
            .Where(ended => ended.EndedAt <= execution.EndedAt)
            .ToList();

        return new StoryCollectionDto(
            tour.Name,
            execution.Status,
            DiscoveredIds(executions).Count,
            tour.Storypoints.Count,
            CollectKeypoints(tour, executions));
    }

    // Everything the tourist found on the tour in all their ended sessions, each story once.
    public async Task<TourStoryCollectionDto> GetTourStoryCollectionAsync(Guid touristId, Guid tourId)
    {
        var executions = await GetEndedExecutionsAsync(touristId, tourId);
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || executions.Count == 0)
        {
            throw new NotFoundException($"Story collection of tour {tourId} does not exist.");
        }

        return new TourStoryCollectionDto(
            tour.Name,
            executions.LastOrDefault(execution => execution.Status == TourExecutionStatus.Completed)?.Id,
            DiscoveredIds(executions).Count,
            tour.Storypoints.Count,
            CollectKeypoints(tour, executions));
    }

    public Task<PageResult<CompletedTourExecutionDto>> GetCompletedSessionsAsync(Guid touristId, int page, int pageSize)
        => _executionReadRepository.GetCompletedSessionsAsync(touristId, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));

    // Archived tours too: the tourist paid for them, and their collections stay.
    public async Task<List<PurchasedTourDto>> GetMyPurchasedToursAsync(Guid touristId)
    {
        var purchasedIds = await _paymentApi.GetPurchasedEntityIdsAsync(touristId, ProductType.Tour);
        return await _executionReadRepository.GetPurchasedToursAsync(touristId, purchasedIds);
    }

    private async Task<List<TourExecution>> GetEndedExecutionsAsync(Guid touristId, Guid tourId)
    {
        return (await _executionRepository.GetByTouristAndTourAsync(touristId, tourId))
            .Where(execution => execution.HasStoryCollection())
            .OrderBy(execution => execution.EndedAt)
            .ToList();
    }

    // The keypoints in the author's order, without those that have no recorded story.
    private static List<CollectionKeypointDto> CollectKeypoints(Tour tour, List<TourExecution> executions)
    {
        // Join keeps the order of discovery.
        var discoveredStorypoints = DiscoveredIds(executions)
            .Join(tour.Storypoints, id => id, storypoint => storypoint.Id, (_, storypoint) => storypoint)
            .ToList();

        return tour.Keypoints
            .Select(keypoint => new CollectionKeypointDto(
                keypoint.Id,
                keypoint.Name,
                executions.Any(execution => execution.CanReadLegStory(keypoint.Id)) ? keypoint.LegStory : null,
                discoveredStorypoints
                    .Where(storypoint => storypoint.KeypointId == keypoint.Id && storypoint.Kind == StorypointKind.OnTheWay)
                    .Select(ToDiscoveredDto)
                    .ToList(),
                discoveredStorypoints
                    .Where(storypoint => storypoint.KeypointId == keypoint.Id && storypoint.Kind == StorypointKind.AtKeypoint)
                    .Select(ToDiscoveredDto)
                    .ToList()))
            .Where(keypoint => keypoint.LegStory is not null
                || keypoint.OnTheWayStorypoints.Count > 0
                || keypoint.AtKeypointStorypoints.Count > 0)
            .ToList();
    }

    // A storypoint found in several sessions counts once, at its first discovery.
    private static List<Guid> DiscoveredIds(List<TourExecution> executions)
    {
        return executions
            .SelectMany(execution => execution.DiscoveredStorypoints)
            .Select(discovered => discovered.StorypointId)
            .Distinct()
            .ToList();
    }

    private static DiscoveredStorypointDto ToDiscoveredDto(Storypoint storypoint)
    {
        return new DiscoveredStorypointDto(
            storypoint.Id,
            storypoint.Name,
            storypoint.Story,
            new CoordinateDto(storypoint.Location.Latitude, storypoint.Location.Longitude));
    }
}
