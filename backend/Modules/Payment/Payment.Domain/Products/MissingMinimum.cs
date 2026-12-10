namespace Payment.Domain.Products;

/// <summary>A minimum of data a tour does not reach yet: how much there is and how much is needed.</summary>
public sealed record MissingMinimum(DemandMinimum What, int Has, int Needs);
