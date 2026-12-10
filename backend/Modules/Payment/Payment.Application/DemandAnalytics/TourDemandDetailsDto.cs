namespace Payment.Application.DemandAnalytics;

public sealed record TourDemandDetailsDto(
    string Name,
    DemandAssessmentDto Assessment,
    List<DailyPurchasesDto> DailyPurchases);
