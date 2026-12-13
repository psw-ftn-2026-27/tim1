namespace Payment.Application.Products;

/// <summary>A product of the signed-in owner, as the forms that pick one of them list it.</summary>
public sealed record OwnedProductDto(
    Guid Id,
    string Name);
