using Games.Domain.Compasses;

namespace Games.Application.Compasses;

public sealed record CompassReadingDto(CompassDirection Direction, DistanceBand Band);
