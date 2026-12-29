namespace Payment.Application.ScratchRewards;

/// <summary>The date of a reward is decided by the server, so it is not asked for.</summary>
public sealed record OfferRewardDto(
    Guid ProductId,
    int Percent,
    int Quantity);
