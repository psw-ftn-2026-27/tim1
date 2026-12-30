namespace Exploration.Domain.AvailabilitySchedules;

// The first and the last departure of a run in which no keypoint is skipped.
public sealed record DepartureWindow(TimeOnly From, TimeOnly To);
