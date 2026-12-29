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
}
