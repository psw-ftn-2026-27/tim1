using Games.Application.ChallengeCompletions;
using Games.Application.GastroChallenges;
using Games.Application.TastingLogs;
using Games.Contracts;
using Games.Domain.GastroChallenges;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly IChallengeCompletionReadRepository _completionReadRepository;
    private readonly IGastroChallengeRepository _gastroChallengeRepository;
    private readonly ITastingLogRepository _tastingLogRepository;
    private readonly GastroRankingCalculator _rankingCalculator;

    public GamesApi(
        IChallengeCompletionReadRepository completionReadRepository,
        IGastroChallengeRepository gastroChallengeRepository,
        ITastingLogRepository tastingLogRepository,
        GastroRankingCalculator rankingCalculator)
    {
        _completionReadRepository = completionReadRepository;
        _gastroChallengeRepository = gastroChallengeRepository;
        _tastingLogRepository = tastingLogRepository;
        _rankingCalculator = rankingCalculator;
    }

    public Task<int> GetTotalExperiencePointsAsync(Guid userId)
    {
        return _completionReadRepository.GetTotalExperiencePointsAsync(userId);
    }

    // Loads the aggregates, because only the calculator decides who has won. It names no winner
    // while a challenge is ongoing, so those need no separate check.
    public async Task<List<WonGastroChallengeDto>> GetWonGastroChallengesAsync(Guid venueId)
    {
        var now = DateTime.UtcNow;
        var wonChallenges = new List<WonGastroChallengeDto>();
        foreach (var challenge in await _gastroChallengeRepository.GetEnteredByAsync(venueId))
        {
            var tastingLogs = await _tastingLogRepository.GetByChallengeAsync(challenge.Id);
            var ranking = _rankingCalculator.Rank(challenge, tastingLogs, now);
            var entry = challenge.Entries.Single(entry => entry.VenueId == venueId);
            if (ranking.Entries.Any(ranked => ranked.EntryId == entry.Id && ranked.IsWinner))
            {
                wonChallenges.Add(new WonGastroChallengeDto(
                    challenge.Id, challenge.Dish, challenge.City, challenge.Period.EndsAt));
            }
        }

        return wonChallenges;
    }
}
