using Games.Application.LocationChallenges;
using Games.Application.LocationChallengeSolving;

namespace Games.Application.LocationChallengeAttempts;

public interface ILocationChallengeAttemptReadRepository
{
    /// <summary>The attempt without its compass, which the queries class adds.</summary>
    Task<LocationChallengeAttemptDto?> GetAsync(Guid challengeId, Guid userId);

    /// <summary>
    /// The locations of the attempt's hidden points not found yet, only for the compass to point at.
    /// They never leave the server.
    /// </summary>
    Task<IReadOnlyList<LocationDto>> GetUndiscoveredPointLocationsAsync(Guid challengeId, Guid userId);

    Task<IReadOnlyList<Guid>> GetSolvedChallengeIdsAsync(Guid userId);
    Task<IReadOnlyList<Guid>> GetStartedChallengeIdsAsync(Guid userId);
}
