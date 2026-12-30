using Games.Application.GastroChallenges;
using Games.Application.LocationChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeBrowsing;

public sealed class GastroChallengeBrowsingQueries
{
    private readonly IGastroChallengeReadRepository _challengeReadRepository;
    private readonly IGastroChallengeRepository _challengeRepository;

    public GastroChallengeBrowsingQueries(
        IGastroChallengeReadRepository challengeReadRepository, IGastroChallengeRepository challengeRepository)
    {
        _challengeReadRepository = challengeReadRepository;
        _challengeRepository = challengeRepository;
    }

    // Only administrators publish challenges and ended ones are left out, so the list stays small and is not paged.
    public Task<IReadOnlyList<OngoingGastroChallengeDto>> GetOngoingAsync()
    {
        return _challengeReadRepository.GetOngoingAsync(DateTime.UtcNow);
    }

    // Loads the aggregate, because it decides whether the challenge is ongoing.
    public async Task<GastroChallengeDto> GetByIdAsync(Guid id)
    {
        var challenge = await _challengeRepository.GetByIdAsync(id);
        if (challenge is null)
        {
            throw new NotFoundException("Izazov ne postoji.");
        }

        return new GastroChallengeDto(
            challenge.Name,
            challenge.Dish,
            challenge.City,
            challenge.Period.StartsAt,
            challenge.Period.EndsAt,
            new LocationDto(challenge.Area.Center.Latitude, challenge.Area.Center.Longitude),
            challenge.Area.RadiusMeters,
            challenge.IsOngoingAt(DateTime.UtcNow));
    }
}
