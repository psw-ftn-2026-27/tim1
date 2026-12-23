using Payment.Domain.Products;
using Payment.Domain.Promotions;

namespace Payment.Application.Products;

/// <summary>
/// A product together with the promotion that applies to it at the moment it was asked about,
/// or without one when no promotion does. What the pair costs is <see cref="PromotionPricing"/>'s
/// to work out; this only says what was found.
/// </summary>
public sealed record OfferedProduct(
    Product Product,
    Promotion? Promotion);
