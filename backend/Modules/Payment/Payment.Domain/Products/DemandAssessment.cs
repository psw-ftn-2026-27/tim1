namespace Payment.Domain.Products;

/// <summary>
/// What the advisor made of a tour: suggestions, selling well, not enough data, or nothing to say.
/// Suggestions are filled only in the first state, and missing minimums only in the third.
/// </summary>
public sealed record DemandAssessment(
    DemandAssessmentKind Kind,
    IReadOnlyList<Suggestion> Suggestions,
    IReadOnlyList<MissingMinimum> MissingMinimums);
