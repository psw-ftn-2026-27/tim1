using Payment.Domain.Requests;

namespace Payment.Application.WalletFunding;

/// <summary>What became of a submitted top-up: approved at once, or waiting for an administrator. Nothing more is shown to the customer.</summary>
public sealed record TopUpOutcomeDto(WalletRequestStatus Status);
