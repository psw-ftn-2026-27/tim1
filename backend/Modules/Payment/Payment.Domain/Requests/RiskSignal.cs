using Shared.Domain.Exceptions;

namespace Payment.Domain.Requests;

/// <summary>
/// One of the signals of a risk assessment: either calculated (a value and a contribution from
/// 0 to 1) or skipped with the reason it could not be calculated. A skipped signal has no value,
/// so it is never mistaken for a zero.
/// </summary>
public sealed record RiskSignal
{
    public RiskSignalKind Kind { get; private init; }
    public decimal? Value { get; private init; }
    public decimal? Contribution { get; private init; }
    public SkipReason? SkippedBecause { get; private init; }

    public bool IsSkipped => SkippedBecause is not null;

    private RiskSignal() { }

    public RiskSignal(RiskSignalKind kind, decimal? value, decimal? contribution, SkipReason? skippedBecause)
    {
        if (skippedBecause is not null && (value is not null || contribution is not null))
        {
            throw new DomainException("A skipped risk signal cannot have a value.");
        }

        if (skippedBecause is null && (value is null || contribution is null))
        {
            throw new DomainException("A risk signal that is not skipped requires a value and a contribution.");
        }

        if (contribution is < 0 or > 1)
        {
            throw new DomainException("The contribution of a risk signal must be between 0 and 1.");
        }

        Kind = kind;
        Value = value;
        Contribution = contribution;
        SkippedBecause = skippedBecause;
    }
}
