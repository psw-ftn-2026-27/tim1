using Exploration.Application.Tours;
using Search.Contracts;

namespace Exploration.Application.TourSearching;

/// <summary>Exploration's part of the global search: published tours, by name, public keypoint names, description, and tags.</summary>
public sealed class TourSearchSource : ISearchSource
{
    private readonly ITourReadRepository _tourReadRepository;

    public TourSearchSource(ITourReadRepository tourReadRepository)
    {
        _tourReadRepository = tourReadRepository;
    }

    public string Group => "tours";

    public string? RequiredRole => null;

    public async Task<SearchSourceResult> SearchAsync(string text, int limit)
    {
        var result = await _tourReadRepository.SearchPublishedAsync(text, limit);
        var hits = result.Hits
            .Select(hit => new SearchHit(hit.Id, "Tour", hit.Name, hit.Description))
            .ToList();
        var suggestion = result.SuggestedWord is null ? null : new SearchSuggestion(result.SuggestedWord, result.SuggestionSimilarity);
        return new SearchSourceResult(hits, result.TotalCount, suggestion);
    }
}
