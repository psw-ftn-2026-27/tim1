using FluentAssertions;
using Payment.Domain.Requests;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Requests;

public class RequestDecisionTests
{
    [Fact]
    public void Administrator_cannot_decide_with_a_level_that_no_longer_holds()
    {
        var assessment = new RiskAssessment([new RiskSignal(RiskSignalKind.RejectedRequests, 1m, 1m, null)]);

        var decision = () => RequestDecision.ByAdministrator(RiskLevel.Low, assessment);

        decision.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(RiskLevel.Medium)]
    [InlineData(RiskLevel.High)]
    [InlineData(RiskLevel.Unknown)]
    public void System_cannot_decide_when_the_risk_is_not_low(RiskLevel level)
    {
        var contribution = level == RiskLevel.Medium ? 0.4m : 0.8m;
        var assessment = level == RiskLevel.Unknown
            ? new RiskAssessment([])
            : new RiskAssessment([new RiskSignal(RiskSignalKind.RejectedRequests, contribution, contribution, null)]);

        var decision = () => RequestDecision.BySystem(assessment, DateTime.UtcNow);

        decision.Should().Throw<DomainException>();
    }
}
