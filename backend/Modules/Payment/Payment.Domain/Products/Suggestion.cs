namespace Payment.Domain.Products;

/// <summary>What the author could change about a tour, why, and the numbers that say so.</summary>
public sealed record Suggestion(
    SuggestionKind Kind,
    string Reason,
    IReadOnlyList<DemandFigure> Figures);
