namespace Exploration.Domain.TourBookings;

// Another departure the planner suggests, as the local day and time a tourist chooses.
public sealed record SuggestedDeparture(DateOnly Date, TimeOnly Departure);
