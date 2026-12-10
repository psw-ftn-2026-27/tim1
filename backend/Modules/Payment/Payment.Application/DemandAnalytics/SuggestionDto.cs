using Payment.Domain.Products;

namespace Payment.Application.DemandAnalytics;

public sealed record SuggestionDto(
    SuggestionKind Kind,
    string Reason,
    List<DemandFigureDto> Figures);
