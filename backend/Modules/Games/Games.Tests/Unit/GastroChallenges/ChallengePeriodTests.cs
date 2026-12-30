using FluentAssertions;
using Games.Domain.GastroChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class ChallengePeriodTests
{
    private static readonly DateTime Publication = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Period_of_exactly_24_hours_is_created()
    {
        var end = Publication.AddHours(24);

        var period = new ChallengePeriod(Publication, end);

        period.StartsAt.Should().Be(Publication);
        period.EndsAt.Should().Be(end);
    }

    [Fact]
    public void Period_shorter_than_24_hours_is_not_created()
    {
        var end = Publication.AddHours(24).AddTicks(-1);

        var creation = () => new ChallengePeriod(Publication, end);

        creation.Should().Throw<DomainException>();
    }
}
