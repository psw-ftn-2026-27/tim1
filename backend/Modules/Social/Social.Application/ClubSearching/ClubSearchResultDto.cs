namespace Social.Application.ClubSearching;

/// <param name="Hits">The best hits, best first.</param>
/// <param name="TotalCount">How many active clubs match, including those beyond <paramref name="Hits"/>.</param>
/// <param name="SuggestedWord">The closest word from club names, or null.</param>
/// <param name="SuggestionSimilarity">From 0 to 1; 1 means the query already is that word.</param>
public sealed record ClubSearchResultDto(List<ClubSearchHitDto> Hits, int TotalCount, string? SuggestedWord, double SuggestionSimilarity);
