using System.Net;
using System.Net.Http.Json;
using Exploration.Application.StorypointAuthoring;
using Exploration.Application.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.StorypointAuthoring;

public class StorypointAuthoringQueryTests : BaseIntegrationTest
{
    public StorypointAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_gets_the_storypoints_of_their_tour_with_all_their_data()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = TourSeed.PublishedThreePointTrail;

        var storypoints = await client.GetFromJsonAsync<List<StorypointDto>>($"/api/exploration/tours/{seeded.Id}/storypoints", JsonOptions);

        storypoints.Should().Equal(seeded.Storypoints.Select(storypoint => new StorypointDto(
            storypoint.Id,
            storypoint.KeypointId,
            storypoint.Kind,
            storypoint.Name,
            storypoint.Story,
            new CoordinateDto(storypoint.Location.Latitude, storypoint.Location.Longitude),
            storypoint.RadiusMeters)));
    }

    // The second explorer bought this tour.
    [Fact]
    public async Task Buyer_cannot_get_the_storypoints_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/{TourSeed.PublishedSoldTrail.Id}/storypoints");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
