using Exploration.Domain.Tours;

namespace Exploration.Domain.AvailabilitySchedules;

public sealed record DeparturePlan(TransportMode Transport, List<PlannedStop> Stops, int FinishMinute)
{
    public int TotalWaitMinutes => Stops.Sum(stop => stop.WaitMinutes);
    public int SkippedCount => Stops.Count(stop => stop.Status == StopStatus.Skipped);
}
