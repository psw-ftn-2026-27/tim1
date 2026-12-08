using Search.Contracts;

namespace Games.Application.ChallengeSearching;

/// <summary>
/// Games' part of the global search: published quizzes, location challenges, and social
/// challenges. Only explorers play challenges, so only they see this group.
/// </summary>
public sealed class ChallengeSearchSource : ISearchSource
{
    private readonly IChallengeSearchReadRepository _challengeSearchReadRepository;

    public ChallengeSearchSource(IChallengeSearchReadRepository challengeSearchReadRepository)
    {
        _challengeSearchReadRepository = challengeSearchReadRepository;
    }

    public string Group => "challenges";

    public string? RequiredRole => "explorer";

    public async Task<SearchSourceResult> SearchAsync(string text, int limit)
    {
        var result = await _challengeSearchReadRepository.SearchPublishedAsync(text, limit);
        var hits = result.Hits
            .Select(hit => new SearchHit(hit.Id, hit.Type, hit.Name, hit.Description))
            .ToList();
        var suggestion = result.SuggestedWord is null ? null : new SearchSuggestion(result.SuggestedWord, result.SuggestionSimilarity);
        return new SearchSourceResult(hits, result.TotalCount, suggestion);
    }
}
