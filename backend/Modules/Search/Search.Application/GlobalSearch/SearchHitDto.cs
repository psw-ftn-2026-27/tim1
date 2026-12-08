namespace Search.Application.GlobalSearch;

public sealed record SearchHitDto(Guid Id, string Type, string Title, string? Subtitle);
