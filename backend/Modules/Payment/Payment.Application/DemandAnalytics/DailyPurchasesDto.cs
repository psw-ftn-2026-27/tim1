namespace Payment.Application.DemandAnalytics;

/// <summary>How many times a tour was bought on one day, counted in UTC.</summary>
public sealed record DailyPurchasesDto(
    DateOnly Day,
    int Purchases);
