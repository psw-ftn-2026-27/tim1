using Payment.Domain.Products;

namespace Payment.Application.DemandAnalytics;

public sealed record MissingMinimumDto(
    DemandMinimum What,
    int Has,
    int Needs);
