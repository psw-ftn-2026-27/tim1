namespace Exploration.Application.TourSearching;

/// <param name="Hits">The best hits, best first.</param>
/// <param name="TotalCount">How many published tours match, including those beyond <paramref name="Hits"/>.</param>
/// <param name="SuggestedWord">The closest word from tour names, or null.</param>
/// <param name="SuggestionSimilarity">From 0 to 1; 1 means the query already is that word.</param>
public sealed record TourSearchResultDto(List<TourSearchHitDto> Hits, int TotalCount, string? SuggestedWord, double SuggestionSimilarity);
