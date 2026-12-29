using FluentAssertions;
using Payment.Domain.Requests;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Requests;

public class RiskSignalTests
{
    [Fact]
    public void Skipped_signal_cannot_have_a_value()
    {
        var creation = () => new RiskSignal(RiskSignalKind.RejectedRequests, 0m, null, SkipReason.NoResolvedRequests);

        creation.Should().Throw<DomainException>();
    }
}
