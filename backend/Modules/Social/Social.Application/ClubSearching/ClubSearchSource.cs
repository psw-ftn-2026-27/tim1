using Search.Contracts;
using Social.Application.Clubs;

namespace Social.Application.ClubSearching;

/// <summary>Social's part of the global search: active clubs, by name and description.</summary>
public sealed class ClubSearchSource : ISearchSource
{
    private readonly IClubReadRepository _clubReadRepository;

    public ClubSearchSource(IClubReadRepository clubReadRepository)
    {
        _clubReadRepository = clubReadRepository;
    }

    public string Group => "clubs";

    public string? RequiredRole => null;

    public async Task<SearchSourceResult> SearchAsync(string text, int limit)
    {
        var result = await _clubReadRepository.SearchActiveAsync(text, limit);
        var hits = result.Hits
            .Select(hit => new SearchHit(hit.Id, "Club", hit.Name, hit.Description))
            .ToList();
        var suggestion = result.SuggestedWord is null ? null : new SearchSuggestion(result.SuggestedWord, result.SuggestionSimilarity);
        return new SearchSourceResult(hits, result.TotalCount, suggestion);
    }
}
