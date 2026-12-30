namespace Exploration.Application.TourBrowsing;

// Both times are null when the tour cannot be done in full on these days.
public sealed record WeekdayRunDto(DayOfWeek FirstDay, DayOfWeek LastDay, TimeOnly? From, TimeOnly? To);
