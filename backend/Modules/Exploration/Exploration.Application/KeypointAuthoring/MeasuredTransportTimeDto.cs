using Exploration.Domain.Tours;

namespace Exploration.Application.KeypointAuthoring;

// The seconds of each leg between consecutive keypoints, in order, as the map measured them.
public sealed record MeasuredTransportTimeDto(TransportMode Transport, List<int> LegSeconds);
