namespace Search.Application.GlobalSearch;

public sealed record SearchGroupDto(string Group, List<SearchHitDto> Hits, int TotalCount);
