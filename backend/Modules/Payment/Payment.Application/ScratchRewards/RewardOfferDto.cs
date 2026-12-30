using Payment.Application.Products;

namespace Payment.Application.ScratchRewards;

/// <summary>What the form of a new reward shows: the date it would hold for and the tours to pick from.</summary>
public sealed record RewardOfferDto(
    DateOnly ScratchDate,
    List<OwnedProductDto> Tours);
