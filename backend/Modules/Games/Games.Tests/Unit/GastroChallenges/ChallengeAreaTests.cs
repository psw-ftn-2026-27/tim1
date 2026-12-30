using FluentAssertions;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class ChallengeAreaTests
{
    private static readonly Location Square = new(45.2551, 19.8451);

    [Theory]
    [InlineData(500)]
    [InlineData(15000)]
    public void Area_with_a_radius_on_the_edges_of_the_range_is_created(int radiusMeters)
    {
        var area = new ChallengeArea(Square, radiusMeters);

        area.RadiusMeters.Should().Be(radiusMeters);
    }

    [Theory]
    [InlineData(499)]
    [InlineData(15001)]
    public void Area_with_a_radius_outside_the_range_is_not_created(int radiusMeters)
    {
        var creation = () => new ChallengeArea(Square, radiusMeters);

        creation.Should().Throw<DomainException>();
    }
}
