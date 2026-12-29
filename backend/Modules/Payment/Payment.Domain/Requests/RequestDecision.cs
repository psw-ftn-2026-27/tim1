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

    private RequestDecision(DecisionMaker decidedBy, RiskAssessment assessment)
    {
        DecidedBy = decidedBy;
        DecidedAt = DateTime.UtcNow;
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

        return new RequestDecision(DecisionMaker.Administrator, assessment);
    }
}
