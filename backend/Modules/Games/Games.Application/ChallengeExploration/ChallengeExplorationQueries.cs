using Exploration.Contracts;
using Games.Application.ChallengeCompletions;
using Games.Application.Compasses;
using Games.Application.ExplorableChallenges;
using Games.Application.ExplorationAreas;
using Games.Application.LocationChallenges;
using Games.Application.PlayerExplorations;
using Games.Domain.Compasses;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.ChallengeExploration;

public sealed class ChallengeExplorationQueries
{
    private readonly IExplorableChallengeReadRepository _challengeReadRepository;
    private readonly IExplorationAreaReadRepository _areaReadRepository;
    private readonly IPlayerExplorationRepository _explorationRepository;
    private readonly IChallengeCompletionRepository _completionRepository;
    private readonly IExplorationApi _explorationApi;
    private readonly IIdentityApi _identityApi;
    private readonly Compass _compass;
    private readonly AreaProgressCalculator _progressCalculator;
    private readonly AreaLeaderboardCalculator _leaderboardCalculator;

    public ChallengeExplorationQueries(
        IExplorableChallengeReadRepository challengeReadRepository,
        IExplorationAreaReadRepository areaReadRepository,
        IPlayerExplorationRepository explorationRepository,
        IChallengeCompletionRepository completionRepository,
        IExplorationApi explorationApi,
        IIdentityApi identityApi,
        Compass compass,
        AreaProgressCalculator progressCalculator,
        AreaLeaderboardCalculator leaderboardCalculator)
    {
        _challengeReadRepository = challengeReadRepository;
        _areaReadRepository = areaReadRepository;
        _explorationRepository = explorationRepository;
        _completionRepository = completionRepository;
        _explorationApi = explorationApi;
        _identityApi = identityApi;
        _compass = compass;
        _progressCalculator = progressCalculator;
        _leaderboardCalculator = leaderboardCalculator;
    }

    // Only discovered challenges are listed. The list is small, because administrators make
    // every challenge, so it is sorted by distance in memory and not paged.
    public async Task<ExplorationMapDto> GetMapAsync(Guid playerId)
    {
        var savedPosition = await _explorationApi.GetCurrentPositionAsync(playerId);
        var position = savedPosition is null ? null : new Location(savedPosition.Latitude, savedPosition.Longitude);
        var publishedChallenges = await _challengeReadRepository.GetPublishedAsync();
        var exploration = await GetExplorationAsync(playerId);
        var solvedChallengeIds = await GetSolvedChallengeIdsAsync(playerId);

        var challenges = publishedChallenges
            .Where(challenge => exploration.HasDiscovered(challenge.Id))
            .Select(challenge => ToDiscovered(challenge, exploration, position, solvedChallengeIds))
            .OrderBy(challenge => challenge.DistanceMeters)
            .ThenBy(challenge => challenge.Name)
            .ToList();
        var compass = position is null
            ? null
            : _compass.PointTo(
                position,
                publishedChallenges
                    .Where(challenge => !exploration.HasDiscovered(challenge.Id))
                    .Select(challenge => ToLocation(challenge.Location)));

        return new ExplorationMapDto(
            savedPosition is null ? null : new LocationDto(savedPosition.Latitude, savedPosition.Longitude),
            challenges,
            compass is null ? null : new CompassReadingDto(compass.Direction, compass.Band),
            ToSummaryDto(exploration.Summarize(solvedChallengeIds)));
    }

    // Published areas are few and do not overlap, so they are not paged.
    public async Task<IReadOnlyList<AreaProgressDto>> GetAreasAsync(Guid playerId)
    {
        var areas = await _areaReadRepository.GetPublishedAsync();
        var publishedChallenges = await _challengeReadRepository.GetPublishedAsync();
        var exploration = await GetExplorationAsync(playerId);
        var completions = await _completionRepository.GetByPlayerAsync(playerId);

        return areas
            .Select(area =>
            {
                var challengeIds = ChallengeIdsInside(area, publishedChallenges);
                var progress = _progressCalculator.Calculate(challengeIds, exploration, completions);
                return new AreaProgressDto(
                    area.Id, area.Name, area.Description, area.Center, area.RadiusMeters,
                    progress.TotalCount, progress.DiscoveredCount, progress.SolvedCount, progress.Status,
                    progress.StartedAt, progress.ExploredAt, progress.ConqueredAt);
            })
            .ToList();
    }

    // The whole ranking is computed in memory, because a rank depends on every other player,
    // and then one page of it is returned.
    public async Task<AreaLeaderboardDto> GetLeaderboardAsync(Guid areaId, Guid playerId, int page, int pageSize)
    {
        var area = await _areaReadRepository.GetVisibleToPlayersAsync(areaId);
        if (area is null)
        {
            throw new NotFoundException($"Exploration area {areaId} does not exist.");
        }

        // An archived area keeps the challenges it held when it was archived, so its leaderboard is locked.
        var challengeIds = area.Status == ExplorationAreaStatus.Archived
            ? area.ArchivedChallengeIds.ToList()
            : ChallengeIdsInside(area, await _challengeReadRepository.GetPublishedAsync());
        var completions = await _completionRepository.GetByChallengesAsync(challengeIds);
        var entries = _leaderboardCalculator.Rank(challengeIds, completions, area.ArchivedAt);

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageEntries = entries.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var players = await _identityApi.GetUsersAsync(pageEntries.Select(entry => entry.PlayerId).ToList());
        var displayNames = players.ToDictionary(player => player.Id, player => player.DisplayName);
        var items = pageEntries
            .Select(entry => new AreaLeaderboardEntryDto(
                entry.Rank, entry.PlayerId, displayNames.GetValueOrDefault(entry.PlayerId, ""), entry.PlayerId == playerId, entry.SolvedCount, entry.ReachedAt, entry.IsConqueror))
            .ToList();

        return new AreaLeaderboardDto(
            area.Id, area.Name, area.Status, challengeIds.Count,
            new PageResult<AreaLeaderboardEntryDto>(items, entries.Count));
    }

    // A player who has never set a position on the exploration map has discovered nothing yet.
    private async Task<PlayerExploration> GetExplorationAsync(Guid playerId)
    {
        return await _explorationRepository.GetByPlayerAsync(playerId) ?? new PlayerExploration(playerId);
    }

    private async Task<HashSet<Guid>> GetSolvedChallengeIdsAsync(Guid playerId)
    {
        var completions = await _completionRepository.GetByPlayerAsync(playerId);
        return completions.Select(completion => completion.ChallengeId).ToHashSet();
    }

    private static DiscoveredChallengeDto ToDiscovered(
        ExplorableChallengeDto challenge,
        PlayerExploration exploration,
        Location? position,
        HashSet<Guid> solvedChallengeIds)
    {
        var location = ToLocation(challenge.Location);
        var explorable = new ExplorableChallenge(challenge.Id, challenge.Type, location);
        var discovery = exploration.Discoveries.Single(discovery => discovery.ChallengeId == challenge.Id);

        return new DiscoveredChallengeDto(
            challenge.Id,
            challenge.Name,
            challenge.Type,
            challenge.Location,
            position?.DistanceTo(location),
            explorable.StateFor(position, solvedChallengeIds.Contains(challenge.Id)),
            discovery.DiscoveredAt);
    }

    private static ExplorationSummaryDto ToSummaryDto(ExplorationSummary summary)
    {
        return new ExplorationSummaryDto(
            summary.DiscoveredByType.Select(count => new ChallengeTypeCountDto(count.Type, count.Count)).ToList(),
            summary.DiscoveredCount,
            summary.SolvedCount,
            summary.SolvedPercentage,
            summary.LastDiscoveredAt);
    }

    private static List<Guid> ChallengeIdsInside(ExplorationAreaDto area, IEnumerable<ExplorableChallengeDto> publishedChallenges)
    {
        var boundary = new AreaBoundary(ToLocation(area.Center), area.RadiusMeters);
        return publishedChallenges
            .Where(challenge => boundary.Contains(ToLocation(challenge.Location)))
            .Select(challenge => challenge.Id)
            .ToList();
    }

    private static Location ToLocation(LocationDto location)
    {
        return new Location(location.Latitude, location.Longitude);
    }
}
