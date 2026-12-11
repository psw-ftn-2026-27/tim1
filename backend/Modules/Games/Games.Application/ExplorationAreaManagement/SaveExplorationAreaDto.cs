using Games.Application.LocationChallenges;

namespace Games.Application.ExplorationAreaManagement;

public sealed record SaveExplorationAreaDto(string Name, string Description, LocationDto Center, int RadiusMeters);
