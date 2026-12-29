namespace Exploration.Domain.AvailabilitySchedules;

// Neighbouring weekdays that share the same best departure window; no window means the tour
// cannot be done in full on those days.
public sealed record WeekdayRun(DayOfWeek FirstDay, DayOfWeek LastDay, DepartureWindow? Window);
