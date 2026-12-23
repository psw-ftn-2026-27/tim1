namespace Shared.Infrastructure.Search;

/// <summary>
/// One row a module's read repository projects from its own table while searching: what the
/// row is, and how similar each of its fields is to the query (PostgreSQL word_similarity,
/// from 0 to 1). <see cref="SearchRanking"/> turns a list of these into ranked hits.
/// A class with init properties rather than a record, so a LINQ query can still filter on
/// the similarities after projecting into it.
/// </summary>
public sealed class SearchCandidate
{
    public Guid Id { get; init; }
    public string Type { get; init; } = "";
    public string Title { get; init; } = "";
    public string? Description { get; init; }

    /// <summary>Similarity of the title (name) to the query.</summary>
    public double TitleSimilarity { get; init; }

    /// <summary>Similarity of the best secondary title, such as a tour's keypoint name; 0 when the content has none.</summary>
    public double SecondarySimilarity { get; init; }

    /// <summary>Similarity of the description or tags, whichever is higher; 0 when the content has none.</summary>
    public double DescriptionSimilarity { get; init; }
}
