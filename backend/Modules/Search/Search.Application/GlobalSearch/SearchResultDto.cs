namespace Search.Application.GlobalSearch;

/// <param name="Groups">Only groups with at least one hit.</param>
/// <param name="Suggestion">The "Did you mean" word, or null.</param>
public sealed record SearchResultDto(List<SearchGroupDto> Groups, string? Suggestion);
