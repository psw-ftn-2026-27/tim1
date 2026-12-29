using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

public sealed record TransportTime
{
    public TransportMode Transport { get; private init; }
    public int Minutes { get; private init; }
    // The seconds of each leg between consecutive keypoints, in order, as the map measured them.
    // Null for a time an author entered by hand before the legs were measured.
    public List<int>? LegSeconds { get; private init; }

    private TransportTime() { }

    public TransportTime(TransportMode transport, List<int> legSeconds)
    {
        if (legSeconds is null || legSeconds.Count == 0)
        {
            throw new DomainException("A transport time requires at least one leg.");
        }
        if (legSeconds.Any(seconds => seconds <= 0))
        {
            throw new DomainException("Every leg of a transport time must take a positive number of seconds.");
        }

        Transport = transport;
        LegSeconds = [.. legSeconds];
        // A very short tour still takes at least a minute, so no tour shows "0 min".
        Minutes = Math.Max(1, (int)Math.Round(legSeconds.Sum() / 60.0, MidpointRounding.AwayFromZero));
    }
}
