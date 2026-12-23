using Search.Contracts;
using Social.Application.Blogs;

namespace Social.Application.BlogSearching;

/// <summary>Social's part of the global search: published blogs, by title and description.</summary>
public sealed class BlogSearchSource : ISearchSource
{
    private readonly IBlogReadRepository _blogReadRepository;

    public BlogSearchSource(IBlogReadRepository blogReadRepository)
    {
        _blogReadRepository = blogReadRepository;
    }

    public string Group => "blogs";

    public string? RequiredRole => null;

    public async Task<SearchSourceResult> SearchAsync(string text, int limit)
    {
        var result = await _blogReadRepository.SearchPublishedAsync(text, limit);
        var hits = result.Hits
            .Select(hit => new SearchHit(hit.Id, "Blog", hit.Title, hit.Description))
            .ToList();
        var suggestion = result.SuggestedWord is null ? null : new SearchSuggestion(result.SuggestedWord, result.SuggestionSimilarity);
        return new SearchSourceResult(hits, result.TotalCount, suggestion);
    }
}
