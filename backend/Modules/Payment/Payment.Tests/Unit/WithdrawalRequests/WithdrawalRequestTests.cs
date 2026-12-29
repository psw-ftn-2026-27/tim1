using FluentAssertions;
using Payment.Domain.Requests;
using Payment.Domain.WithdrawalRequests;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.WithdrawalRequests;

public class WithdrawalRequestTests
{
    private static RequestDecision CreateDecision() =>
        RequestDecision.ByAdministrator(RiskLevel.Unknown, new RiskAssessment([]));

    [Fact]
    public void Withdrawal_that_has_been_decided_cannot_be_decided_again_and_keeps_its_record()
    {
        var request = new WithdrawalRequest(Guid.NewGuid(), 1000m);
        var firstDecision = CreateDecision();
        request.Approve(firstDecision);

        var secondDecision = () => request.Reject("Too late.", CreateDecision());

        secondDecision.Should().Throw<DomainException>();
        request.Decision.Should().BeSameAs(firstDecision);
    }
}
