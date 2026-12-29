using Shared.Domain.Exceptions;

namespace Payment.Domain.Requests;

/// <summary>
/// The risk of a wallet request: its signals, their average as the score, and the level the
/// score falls in. The level is worked out only when an assessment is made; one read back from
/// storage keeps the level it was saved with. The boundaries and weights live here only.
/// </summary>
public sealed record RiskAssessment
{
    private const decimal MediumFrom = 0.3m;
    private const decimal HighFrom = 0.6m;

    // Every signal weighs the same, so the score is a plain average of the calculated signals.
    private List<RiskSignal> _signals = [];

    public IReadOnlyList<RiskSignal> Signals => _signals;
    public decimal Score { get; private init; }
    public RiskLevel Level { get; private init; }

    private RiskAssessment() { }

    public RiskAssessment(IEnumerable<RiskSignal> signals)
    {
        _signals = [.. signals];
        var calculated = _signals.Where(signal => !signal.IsSkipped).ToList();

        if (calculated.Count == 0)
        {
            Score = 0;
            Level = RiskLevel.Unknown;
            return;
        }

        Score = calculated.Average(signal => signal.Contribution!.Value);
        Level = Score >= HighFrom ? RiskLevel.High
            : Score >= MediumFrom ? RiskLevel.Medium
            : RiskLevel.Low;

        // One signal at its maximum is a reason for attention however calm the others are.
        if (Level == RiskLevel.Low && calculated.Any(signal => signal.Contribution == 1))
        {
            Level = RiskLevel.Medium;
        }
    }

    /// <summary>The calculated signal that contributes most, or null when there is none.</summary>
    public RiskSignal? StrongestSignal => _signals
        .Where(signal => !signal.IsSkipped)
        .OrderByDescending(signal => signal.Contribution)
        .FirstOrDefault();
}
