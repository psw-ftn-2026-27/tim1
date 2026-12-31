namespace Exploration.Domain.TourBookings;

// The planned entry of a group into a premium venue. EntryAt is in UTC; EntryMinute is the same
// moment in minutes after midnight of the local departure day, like the stops of a departure plan.
public sealed record VenueEntry(Guid KeypointId, Guid VenueId, DateTime EntryAt, int EntryMinute, bool HasRoom);
