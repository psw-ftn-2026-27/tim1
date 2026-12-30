using Games.Application.GastroChallenges;
using Games.Application.TastingLogs;
using Games.Domain.GastroChallenges;
using Hospitality.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeRanking;

public sealed class GastroChallengeRankingQueries
{
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly ITastingLogRepository _tastingLogRepository;
    private readonly GastroRankingCalculator _rankingCalculator;
    private readonly IHospitalityApi _hospitalityApi;

    public GastroChallengeRankingQueries(
        IGastroChallengeRepository challengeRepository,
        ITastingLogRepository tastingLogRepository,
        GastroRankingCalculator rankingCalculator,
        IHospitalityApi hospitalityApi)
    {
        _challengeRepository = challengeRepository;
        _tastingLogRepository = tastingLogRepository;
        _rankingCalculator = rankingCalculator;
        _hospitalityApi = hospitalityApi;
    }

    // Loads the aggregates, because the ranking is derived from them by a domain service.
    public async Task<GastroChallengeRankingDto> GetRankingAsync(Guid challengeId)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var tastingLogs = await _tastingLogRepository.GetByChallengeAsync(challengeId);
        var now = DateTime.UtcNow;
        var ranking = _rankingCalculator.Rank(challenge, tastingLogs, now);

        var venues = await _hospitalityApi.GetVenuesAsync(challenge.Entries.Select(entry => entry.VenueId).ToList());
        var entries = ranking.Entries
            .Join(challenge.Entries, ranked => ranked.EntryId, entry => entry.Id, (ranked, entry) => new { ranked, entry })
            .Join(venues, row => row.entry.VenueId, venue => venue.Id, (row, venue) => new RankedEntryDto(
                row.entry.Id,
                row.entry.Dish.Name,
                row.entry.ImageId,
                venue.Name,
                row.ranked.Place,
                row.ranked.WinPercentage,
                row.ranked.Wins,
                row.ranked.Losses,
                row.ranked.ExplorerCount,
                row.ranked.IsWinner))
            .ToList();

        return new GastroChallengeRankingDto(
            challenge.Name,
            challenge.Dish,
            challenge.City,
            challenge.Period.EndsAt,
            challenge.IsOngoingAt(now),
            GastroRankingCalculator.MinExplorers,
            entries,
            ranking.NoWinnerReason);
    }

    // Names belong to Hospitality, so the duels can be sorted by them only here.
    public async Task<IReadOnlyList<DuelDto>> GetDuelsAsync(Guid challengeId, Guid entryId)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var entry = challenge.GetEntry(entryId);
        var tastingLogs = await _tastingLogRepository.GetByChallengeAsync(challengeId);
        var duels = _rankingCalculator.GetDuels(entry.Id, tastingLogs);

        var venues = await _hospitalityApi.GetVenuesAsync(challenge.Entries.Select(entry => entry.VenueId).ToList());
        return duels
            .Join(challenge.Entries, duel => duel.OpponentEntryId, opponent => opponent.Id, (duel, opponent) => new { duel, opponent })
            .Join(venues, row => row.opponent.VenueId, venue => venue.Id, (row, venue) => new DuelDto(
                row.opponent.Id, venue.Name, row.duel.Wins, row.duel.Losses))
            .OrderBy(duel => duel.OpponentVenueName)
            .ToList();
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
