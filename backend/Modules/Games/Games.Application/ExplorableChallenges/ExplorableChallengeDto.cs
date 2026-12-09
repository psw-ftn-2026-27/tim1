using Games.Application.LocationChallenges;
using Games.Domain.ChallengeCompletions;

namespace Games.Application.ExplorableChallenges;

/// <summary>A published challenge with a place on the map, whatever its type.</summary>
public sealed record ExplorableChallengeDto(Guid Id, string Name, ChallengeType Type, LocationDto Location);
