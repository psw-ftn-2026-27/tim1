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
}
