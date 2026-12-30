namespace Exploration.Application.KeypointAvailabilityEditing;

// Both times empty means the keypoint is closed on that date.
public sealed record AvailabilityExceptionDto(DateOnly Date, TimeOnly? From, TimeOnly? To);
