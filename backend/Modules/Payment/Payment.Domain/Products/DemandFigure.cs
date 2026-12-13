namespace Payment.Domain.Products;

/// <summary>One number a suggestion rests on, with what it counts.</summary>
public sealed record DemandFigure(string Name, decimal Value);
