namespace Games.Domain.Compasses;

/// <summary>A rough direction and distance to a target, never its exact location.</summary>
public sealed record CompassReading(CompassDirection Direction, DistanceBand Band);
