using Search.Contracts;

namespace Search.Application.GlobalSearch;

/// <summary>
/// Composes the global search from every module's <see cref="ISearchSource"/>. Search owns
/// no data: each source searches its own module's tables.
/// </summary>
public sealed class GlobalSearchQueries
{
    public const int MinimumQueryLength = 2;
    public const int HitsPerGroup = 3;

    private readonly IEnumerable<ISearchSource> _sources;

    public GlobalSearchQueries(IEnumerable<ISearchSource> sources)
    {
        _sources = sources;
    }

    public async Task<SearchResultDto> SearchAsync(string? text, IReadOnlyCollection<string> roles)
    {
        text = text?.Trim() ?? "";
        if (text.Length < MinimumQueryLength)
        {
            return new SearchResultDto([], null);
        }

        var groups = new List<SearchGroupDto>();
        SearchSuggestion? bestSuggestion = null;

        // One source after another, not in parallel: two sources of one module share its DbContext.
        foreach (var source in _sources.Where(source => source.RequiredRole is null || roles.Contains(source.RequiredRole)))
        {
            var result = await source.SearchAsync(text, HitsPerGroup);
            if (result.TotalCount > 0)
            {
                var hits = result.Hits.Select(hit => new SearchHitDto(hit.Id, hit.Type, hit.Title, hit.Subtitle)).ToList();
                groups.Add(new SearchGroupDto(source.Group, hits, result.TotalCount));
            }

            if (result.Suggestion is not null && (bestSuggestion is null || result.Suggestion.Similarity > bestSuggestion.Similarity))
            {
                bestSuggestion = result.Suggestion;
            }
        }

        var suggestion = bestSuggestion is null || bestSuggestion.Similarity >= 1 ? null : bestSuggestion.Word;
        return new SearchResultDto(groups, suggestion);
    }
}
