using FluentAssertions;
using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Domain.Venues;
using Shared.Domain.Exceptions;
using Xunit;

namespace Hospitality.Tests.Unit.Venues;

public class VenueTests
{
    [Fact]
    public void Venue_cannot_be_opened_from_an_application_that_was_not_accepted()
    {
        var pending = new PartnershipApplication(
            "Dunav", VenueType.Restaurant, "Dunavska 5", new GeoLocation(45, 19), "Mira", "dunav@test.com", "021", null);

        var open = () => new Venue(pending, Guid.NewGuid());

        open.Should().Throw<DomainException>();
    }

    [Fact]
    public void Capacity_of_zero_is_accepted_and_stored()
    {
        var venue = CreateVenue();

        venue.ChangeHourlyCapacity(0);

        venue.HourlyCapacity.Should().Be(0);
    }

    [Fact]
    public void Negative_capacity_is_rejected_and_the_previous_capacity_stays()
    {
        var venue = CreateVenue();
        venue.ChangeHourlyCapacity(20);

        var change = () => venue.ChangeHourlyCapacity(-1);

        change.Should().Throw<DomainException>();
        venue.HourlyCapacity.Should().Be(20);
    }

    private static Venue CreateVenue()
    {
        var application = new PartnershipApplication(
            "Dunav", VenueType.Restaurant, "Dunavska 5", new GeoLocation(45, 19), "Mira", "dunav@test.com", "021", null);
        application.Accept(Guid.NewGuid(), DateTime.UtcNow);
        return new Venue(application, Guid.NewGuid());
    }
}
