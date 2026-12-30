using Games.Application.GastroChallenges;
using Games.Application.TastingLogs;
using Games.Domain.GastroChallenges;
using Hospitality.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeTasting;

public sealed class GastroChallengeTastingQueries
{
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly ITastingLogRepository _tastingLogRepository;
    private readonly ITastingLogReadRepository _tastingLogReadRepository;
    private readonly IHospitalityApi _hospitalityApi;

    public GastroChallengeTastingQueries(
        IGastroChallengeRepository challengeRepository,
        ITastingLogRepository tastingLogRepository,
        ITastingLogReadRepository tastingLogReadRepository,
        IHospitalityApi hospitalityApi)
    {
        _challengeRepository = challengeRepository;
        _tastingLogRepository = tastingLogRepository;
        _tastingLogReadRepository = tastingLogReadRepository;
        _hospitalityApi = hospitalityApi;
    }

    // Loads the aggregates, because they decide when the next tasting is possible and whether the
    // challenge is ongoing. A comparison left unfinished when the challenge ends no longer waits.
    public async Task<MyTastingsDto> GetMyTastingsAsync(Guid userId, Guid challengeId)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var tastingLog = await _tastingLogRepository.GetByExplorerAsync(challengeId, userId);
        if (tastingLog is null)
        {
            return new MyTastingsDto([], NextTastingAt: null, HasPendingComparison: false);
        }

        return new MyTastingsDto(
            tastingLog.Tastings.Select(tasting => tasting.EntryId).ToList(),
            tastingLog.NextTastingAt,
            tastingLog.PendingComparison is not null && challenge.IsOngoingAt(DateTime.UtcNow));
    }

    // Loads the challenge only because it decides whether it is ongoing; the dishes are projected.
    public async Task<PendingComparisonDto> GetPendingComparisonAsync(Guid userId, Guid challengeId)
    {
        var challenge = await GetChallengeAsync(challengeId);
        if (!challenge.IsOngoingAt(DateTime.UtcNow))
        {
            return new PendingComparisonDto([], ComparisonObstacle.Ended);
        }

        var dishes = await _tastingLogReadRepository.GetPendingComparisonAsync(challengeId, userId);
        if (dishes.Count == 0)
        {
            return new PendingComparisonDto([], ComparisonObstacle.NothingPending);
        }

        var venues = await _hospitalityApi.GetVenuesAsync(dishes.Select(dish => dish.VenueId).ToList());
        var comparedDishes = dishes
            .Join(venues, dish => dish.VenueId, venue => venue.Id, (dish, venue) => new ComparedDishDto(
                dish.EntryId, dish.DishName, dish.ImageId, venue.Name))
            .ToList();

        return new PendingComparisonDto(comparedDishes, Obstacle: null);
    }

    private async Task<GastroChallenge> GetChallengeAsync(Guid challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge is null)
        {
            throw new NotFoundException("Izazov ne postoji.");
        }

        return challenge;
    }
}
