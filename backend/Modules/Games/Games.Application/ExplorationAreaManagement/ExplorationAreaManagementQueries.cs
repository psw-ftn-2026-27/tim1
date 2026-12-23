using Games.Application.ChallengeCompletions;
using Games.Application.ExplorableChallenges;
using Games.Application.ExplorationAreas;
using Games.Application.LocationChallenges;
using Games.Application.PlayerExplorations;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Shared.Domain.Exceptions;

namespace Games.Application.ExplorationAreaManagement;

public sealed class ExplorationAreaManagementQueries
{
    private readonly IExplorationAreaReadRepository _areaReadRepository;
    private readonly IExplorableChallengeReadRepository _challengeReadRepository;
    private readonly IPlayerExplorationRepository _explorationRepository;
    private readonly IChallengeCompletionRepository _completionRepository;
    private readonly AreaStatisticsCalculator _statisticsCalculator;

    public ExplorationAreaManagementQueries(
        IExplorationAreaReadRepository areaReadRepository,
        IExplorableChallengeReadRepository challengeReadRepository,
        IPlayerExplorationRepository explorationRepository,
        IChallengeCompletionRepository completionRepository,
        AreaStatisticsCalculator statisticsCalculator)
    {
        _areaReadRepository = areaReadRepository;
        _challengeReadRepository = challengeReadRepository;
        _explorationRepository = explorationRepository;
        _completionRepository = completionRepository;
        _statisticsCalculator = statisticsCalculator;
    }

    // Administrators make every area, so the list stays small and is not paged.
    public async Task<IReadOnlyList<ExplorationAreaSummaryDto>> GetAllAsync()
    {
        var areas = await _areaReadRepository.GetAllAsync();
        var publishedChallenges = await _challengeReadRepository.GetPublishedAsync();

        return areas
            .Select(area => new ExplorationAreaSummaryDto(
                area.Id,
                area.Name,
                area.Status,
                area.RadiusMeters,
                ChallengesInside(area, publishedChallenges).Count))
            .ToList();
    }

    public async Task<ExplorationAreaDto> GetByIdAsync(Guid id)
    {
        var area = await _areaReadRepository.GetByIdAsync(id);
        if (area is null)
        {
            throw new NotFoundException($"Exploration area {id} does not exist.");
        }

        return area;
    }

    public async Task<ExplorationAreaStatisticsDto> GetStatisticsAsync(Guid id)
    {
        var area = await GetByIdAsync(id);
        var areaChallenges = ChallengesInside(area, await _challengeReadRepository.GetPublishedAsync());
        var challengeIds = areaChallenges.Select(challenge => challenge.Id).ToList();
        var explorations = await _explorationRepository.GetDiscoveringAnyAsync(challengeIds);
        var completions = await _completionRepository.GetByChallengesAsync(challengeIds);

        var statistics = _statisticsCalculator.Calculate(
            areaChallenges.Select(ToExplorable).ToList(), explorations, completions);

        return new ExplorationAreaStatisticsDto(
            area.Id,
            area.Name,
            area.Status,
            areaChallenges.Count,
            statistics.ChallengesByType.Select(count => new ChallengeTypeCountDto(count.Type, count.Count)).ToList(),
            statistics.DiscoveringPlayerCount,
            statistics.ConqueredPercentage,
            statistics.AverageTimeToSolve?.TotalMinutes,
            ToSolveRateDto(statistics.MostDiscoveredLeastSolved, areaChallenges));
    }

    private static ChallengeSolveRateDto? ToSolveRateDto(ChallengeSolveRate? rate, List<ExplorableChallengeDto> areaChallenges)
    {
        if (rate is null)
        {
            return null;
        }

        var challenge = areaChallenges.Single(challenge => challenge.Id == rate.ChallengeId);
        return new ChallengeSolveRateDto(challenge.Id, challenge.Name, challenge.Type, rate.DiscoveredCount, rate.SolvedCount);
    }

    private static List<ExplorableChallengeDto> ChallengesInside(
        ExplorationAreaDto area, IEnumerable<ExplorableChallengeDto> publishedChallenges)
    {
        var boundary = new AreaBoundary(ToLocation(area.Center), area.RadiusMeters);
        return publishedChallenges.Where(challenge => boundary.Contains(ToLocation(challenge.Location))).ToList();
    }

    private static ExplorableChallenge ToExplorable(ExplorableChallengeDto challenge)
    {
        return new ExplorableChallenge(challenge.Id, challenge.Type, ToLocation(challenge.Location));
    }

    private static Location ToLocation(LocationDto location)
    {
        return new Location(location.Latitude, location.Longitude);
    }
}
