using Shared.Domain.Exceptions;

namespace Payment.Domain.Requests;

/// <summary>
/// The record kept with a decision on a wallet request: who decided, when, and the assessment
/// the decision rested on. It is made together with the decision and never changes afterwards.
/// </summary>
public sealed record RequestDecision
{
    public DecisionMaker DecidedBy { get; private init; }
    public DateTime DecidedAt { get; private init; }
    public RiskAssessment Assessment { get; private init; } = null!;

    private RequestDecision() { }

    private RequestDecision(DecisionMaker decidedBy, RiskAssessment assessment, DateTime decidedAt)
    {
        DecidedBy = decidedBy;
        DecidedAt = decidedAt;
        Assessment = assessment;
    }

    /// <summary>
    /// A decision of an administrator, who decided on the level they saw. When the assessment now
    /// gives another level, the decision is refused so the administrator sees the new one first.
    /// </summary>
    public static RequestDecision ByAdministrator(RiskLevel seenLevel, RiskAssessment assessment)
    {
        if (seenLevel != assessment.Level)
        {
            throw new DomainException("The risk level has changed since it was shown.");
        }

        return new RequestDecision(DecisionMaker.Administrator, assessment, DateTime.UtcNow);
    }

    /// <summary>
    /// A decision of the system, which may decide only on a low risk. The time comes from the
    /// caller, so the check that allowed the decision and the record use the same time.
    /// </summary>
    public static RequestDecision BySystem(RiskAssessment assessment, DateTime decidedAt)
    {
        if (assessment.Level != RiskLevel.Low)
        {
            throw new DomainException("The system can decide only on a low risk.");
        }

        return new RequestDecision(DecisionMaker.System, assessment, decidedAt);
    }
}
