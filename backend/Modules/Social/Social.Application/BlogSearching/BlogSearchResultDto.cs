namespace Social.Application.BlogSearching;

/// <param name="Hits">The best hits, best first.</param>
/// <param name="TotalCount">How many published blogs match, including those beyond <paramref name="Hits"/>.</param>
/// <param name="SuggestedWord">The closest word from blog names, or null.</param>
/// <param name="SuggestionSimilarity">From 0 to 1; 1 means the query already is that word.</param>
public sealed record BlogSearchResultDto(List<BlogSearchHitDto> Hits, int TotalCount, string? SuggestedWord, double SuggestionSimilarity);
