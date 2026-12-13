using Payment.Domain.Products;

namespace Payment.Application.DemandAnalytics;

/// <summary>Suggestions are filled only for the Suggestions kind, and missing minimums only for NotEnoughData.</summary>
public sealed record DemandAssessmentDto(
    DemandAssessmentKind Kind,
    List<SuggestionDto> Suggestions,
    List<MissingMinimumDto> MissingMinimums);
