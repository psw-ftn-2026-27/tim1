using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Hospitality.Application.Venues;
using Hospitality.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Hospitality.Tests.Integration.VenueOverview;

public class VenueOverviewQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/hospitality/venues/mine";

    public VenueOverviewQueryTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_sees_their_venue()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var venue = await client.GetFromJsonAsync<VenueDto>(Url, JsonOptions);

        venue!.Id.Should().Be(VenueSeed.Vidikovac.Id);
        venue.Name.Should().Be(VenueSeed.Vidikovac.Name);
        venue.Latitude.Should().Be(VenueSeed.Vidikovac.Location.Latitude);
        venue.HourlyCapacity.Should().Be(VenueSeed.Vidikovac.HourlyCapacity);
    }

    [Fact]
    public async Task Owner_never_sees_the_venue_of_another_owner()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "venue");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Explorer_has_no_venue_page()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
