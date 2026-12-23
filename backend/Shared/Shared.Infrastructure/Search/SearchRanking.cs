using System.Linq.Expressions;

namespace Shared.Infrastructure.Search;

/// <summary>What a search over one kind of content found: the hits, best first, and the closest existing word for "Did you mean".</summary>
public sealed record SearchOutcome(List<SearchCandidate> Hits, string? SuggestedWord, double SuggestionSimilarity);

/// <summary>
/// The rules smart search ranks by, in one place for every module. The thresholds and
/// weights are a first guess meant to be tuned: see backend/Modules/Search/README.md.
/// </summary>
public static class SearchRanking
{
    /// <summary>A row is a hit when at least one of its fields is at least this similar to the query.</summary>
    public const double MatchThreshold = 0.3;

    /// <summary>A title at least this similar to the query may supply the "Did you mean" word, even when the row is not a hit.</summary>
    public const double SuggestionThreshold = 0.2;

    private const double TitleWeight = 3;
    private const double SecondaryWeight = 2;
    private const double DescriptionWeight = 1;

    // Larger than any weighted similarity, so a title that starts with the query always ranks first.
    private const double TitlePrefixBonus = TitleWeight;

    /// <summary>
    /// The filter a repository applies in SQL after projecting its rows into candidates, so it
    /// loads only rows that can be a hit or supply the suggestion.
    /// </summary>
    public static readonly Expression<Func<SearchCandidate, bool>> IsCandidate = candidate =>
        candidate.TitleSimilarity >= SuggestionThreshold
        || candidate.SecondarySimilarity >= MatchThreshold
        || candidate.DescriptionSimilarity >= MatchThreshold;

    /// <summary>
    /// Ranks the candidates a repository loaded (rows passing <see cref="MatchThreshold"/> on
    /// any field, or <see cref="SuggestionThreshold"/> on the title) and picks the suggestion.
    /// </summary>
    public static SearchOutcome Rank(string query, List<SearchCandidate> candidates)
    {
        var normalizedQuery = SearchText.Normalize(query.Trim());

        var hits = candidates
            .Where(IsHit)
            .OrderByDescending(candidate => Score(normalizedQuery, candidate))
            .ThenBy(candidate => candidate.Title)
            .ToList();

        var suggestion = SuggestWord(normalizedQuery, candidates
            .Where(candidate => candidate.TitleSimilarity >= SuggestionThreshold)
            .Select(candidate => candidate.Title));

        return new SearchOutcome(hits, suggestion?.Word, suggestion?.Similarity ?? 0);
    }

    private static bool IsHit(SearchCandidate candidate)
    {
        return candidate.TitleSimilarity >= MatchThreshold
            || candidate.SecondarySimilarity >= MatchThreshold
            || candidate.DescriptionSimilarity >= MatchThreshold;
    }

    private static double Score(string normalizedQuery, SearchCandidate candidate)
    {
        var best = Math.Max(
            TitleWeight * candidate.TitleSimilarity,
            Math.Max(SecondaryWeight * candidate.SecondarySimilarity, DescriptionWeight * candidate.DescriptionSimilarity));
        var prefixBonus = SearchText.Normalize(candidate.Title).StartsWith(normalizedQuery) ? TitlePrefixBonus : 0;
        return best + prefixBonus;
    }

    // The single word from the titles closest to the query. Similarity 1 means the query is
    // already an existing word (up to letter case and diacritics), so there is nothing to suggest.
    // Only a one-word query gets a suggestion: a word is compared with a word.
    private static (string Word, double Similarity)? SuggestWord(string normalizedQuery, IEnumerable<string> titles)
    {
        if (normalizedQuery.Any(char.IsWhiteSpace))
        {
            return null;
        }

        (string Word, double Similarity)? best = null;
        foreach (var word in titles.SelectMany(SplitIntoWords).Distinct())
        {
            var similarity = TrigramSimilarity(normalizedQuery, SearchText.Normalize(word));
            if (similarity >= SuggestionThreshold && (best is null || similarity > best.Value.Similarity))
            {
                best = (word, similarity);
            }
        }

        return best;
    }

    private static IEnumerable<string> SplitIntoWords(string title)
    {
        return title
            .Split(title.Where(character => !char.IsLetterOrDigit(character)).Distinct().ToArray(),
                StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length > 1);
    }

    // The same measure PostgreSQL's pg_trgm uses for one word: the share of three-letter
    // pieces the two words have in common. Equal words give 1.
    private static double TrigramSimilarity(string first, string second)
    {
        if (first == second)
        {
            return 1;
        }

        var firstTrigrams = Trigrams(first);
        var secondTrigrams = Trigrams(second);
        var common = firstTrigrams.Intersect(secondTrigrams).Count();
        var all = firstTrigrams.Union(secondTrigrams).Count();
        return all == 0 ? 0 : (double)common / all;
    }

    private static HashSet<string> Trigrams(string word)
    {
        var padded = $"  {word} ";
        var trigrams = new HashSet<string>();
        for (var start = 0; start + 3 <= padded.Length; start++)
        {
            trigrams.Add(padded.Substring(start, 3));
        }

        return trigrams;
    }
}
