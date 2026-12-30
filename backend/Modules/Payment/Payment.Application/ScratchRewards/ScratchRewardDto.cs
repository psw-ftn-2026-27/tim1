using Payment.Domain.ScratchRewards;

namespace Payment.Application.ScratchRewards;

public sealed record ScratchRewardDto(
    Guid Id,
    string ProductName,
    int Percent,
    DateOnly ScratchDate,
    int GivenCount,
    int Quantity,
    ScratchRewardStatus Status);
