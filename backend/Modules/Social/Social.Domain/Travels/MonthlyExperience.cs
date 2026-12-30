namespace Social.Domain.Travels;

/// <summary>The experience points earned in one month. Month is the first day of that month.</summary>
public sealed record MonthlyExperience(DateOnly Month, int ExperiencePoints);
