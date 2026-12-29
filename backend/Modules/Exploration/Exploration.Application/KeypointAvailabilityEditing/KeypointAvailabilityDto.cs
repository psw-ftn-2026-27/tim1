namespace Exploration.Application.KeypointAvailabilityEditing;

public sealed record KeypointAvailabilityDto(Guid KeypointId, string KeypointName, AvailabilityDto Availability);
