namespace Search.Contracts;

/// <param name="Hits">The best hits, best first.</param>
/// <param name="TotalCount">How many hits there are, including those beyond <paramref name="Hits"/>.</param>
/// <param name="Suggestion">The closest existing word, or null when no word is close enough.</param>
public sealed record SearchSourceResult(List<SearchHit> Hits, int TotalCount, SearchSuggestion? Suggestion);
