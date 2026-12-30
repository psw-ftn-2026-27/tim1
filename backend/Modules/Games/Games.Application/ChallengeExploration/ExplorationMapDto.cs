using Games.Application.Compasses;
using Games.Application.ExplorableChallenges;
using Games.Application.LocationChallenges;
using Games.Domain.ChallengeCompletions;
using Games.Domain.PlayerExplorations;

namespace Games.Application.ChallengeExploration;

/// <summary>
/// The exploration map shows only discovered challenges. Position is null until the player sets
/// one; Compass is null without a position or when no undiscovered challenge is left.
/// </summary>
public sealed record ExplorationMapDto(
    LocationDto? Position,
    IReadOnlyList<DiscoveredChallengeDto> Challenges,
    CompassReadingDto? Compass,
    ExplorationSummaryDto Summary);

/// <summary>DistanceMeters is null while the player has no position.</summary>
public sealed record DiscoveredChallengeDto(
    Guid Id,
    string Name,
    ChallengeType Type,
    LocationDto Location,
    double? DistanceMeters,
    DiscoveredChallengeState State,
    DateTime DiscoveredAt);

public sealed record ExplorationSummaryDto(
    IReadOnlyList<ChallengeTypeCountDto> DiscoveredByType,
    int DiscoveredCount,
    int SolvedCount,
    double SolvedPercentage,
    DateTime? LastDiscoveredAt);
