namespace Social.Application.TravelViewing;

/// <summary>Month is the first day of the month the points were earned in.</summary>
public sealed record MonthlyExperienceDto(DateOnly Month, int ExperiencePoints);
