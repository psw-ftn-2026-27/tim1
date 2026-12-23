namespace Search.Contracts;

/// <param name="Type">What the hit is, such as "Tour" or "Quiz"; the frontend opens it by type and ID.</param>
/// <param name="Subtitle">A short line under the title, such as the description, or null.</param>
public sealed record SearchHit(Guid Id, string Type, string Title, string? Subtitle);
