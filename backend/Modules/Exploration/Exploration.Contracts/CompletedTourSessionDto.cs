namespace Exploration.Contracts;

public sealed record CompletedTourSessionDto(
    Guid SessionId,
    Guid TourId,
    string TourName,
    DateTime CompletedAt,
    Guid FirstCompletedSessionId,
    int? FirstCompletedSessionRequiredKeypointCount);
