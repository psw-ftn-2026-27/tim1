using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourAreaTests
{
    [Fact]
    public void Area_is_centered_on_the_keypoints_and_reaches_the_farthest_one_with_a_margin()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));
        tour.AddKeypoint("Sever", "Prva stanica.", Guid.NewGuid(), null, true, new Coordinate(45.26, 19.83));
        tour.AddKeypoint("Jug", "Druga stanica.", Guid.NewGuid(), null, false, new Coordinate(45.24, 19.83));

        var area = tour.GetArea()!;

        area.Center.Latitude.Should().BeApproximately(45.25, 0.000001);
        area.Center.Longitude.Should().BeApproximately(19.83, 0.000001);
        // 0.01 degrees of latitude is about 1112 meters.
        area.RadiusMeters.Should().BeInRange(1112 + Tour.AreaMarginMeters, 1113 + Tour.AreaMarginMeters);
    }

    [Fact]
    public void Tour_without_keypoints_has_no_area()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));

        tour.GetArea().Should().BeNull();
    }
}
