namespace Exploration.Application.DeparturePlanning;

// A keypoint at a premium venue. The entry is in minutes after midnight of the departure day.
// HasRoom is null when the plan was asked without the number of people.
public sealed record VenueStopDto(int Position, string VenueName, int EntryMinute, bool? HasRoom);
