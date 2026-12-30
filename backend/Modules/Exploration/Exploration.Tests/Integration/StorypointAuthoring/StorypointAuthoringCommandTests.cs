using System.Net;
using System.Net.Http.Json;
using Exploration.Application.StorypointAuthoring;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.StorypointAuthoring;

public class StorypointAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly Tour ThreePointTour = TourSeed.PublishedThreePointTrail;
    private static readonly Storypoint ThreePointStorypoint = TourSeed.PublishedThreePointTrail.Storypoints[0];
    private static readonly Tour SoldTour = TourSeed.PublishedSoldTrail;
    private static readonly Storypoint SoldStorypoint = TourSeed.PublishedSoldTrail.Storypoints[0];

    public StorypointAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    private static string StorypointsUrl(Guid tourId) => $"/api/exploration/tours/{tourId}/storypoints";

    private static string StorypointUrl(Guid tourId, Guid storypointId) => $"{StorypointsUrl(tourId)}/{storypointId}";

    private static AddStorypointDto NewStorypoint(Guid keypointId, int radiusMeters = 50) =>
        new(keypointId, StorypointKind.OnTheWay, "Stara česma", "Česma je starija od ulice.", new CoordinateDto(45.2655, 19.8338), radiusMeters);

    private static UpdateStorypointDto ChangedStorypoint(Guid keypointId, int radiusMeters = 120) =>
        new(keypointId, StorypointKind.AtKeypoint, "Izmenjen naziv", "Izmenjena priča.", new CoordinateDto(45.2670, 19.8330), radiusMeters);

    [Fact]
    public async Task Author_adds_a_storypoint_to_a_published_tour_that_has_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = NewStorypoint(SoldTour.Keypoints[2].Id);
        var seededIds = SoldTour.Storypoints.Select(storypoint => storypoint.Id).ToList();

        var response = await client.PostAsJsonAsync(StorypointsUrl(SoldTour.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var added = assertContext.Tours.Single(tour => tour.Id == SoldTour.Id).Storypoints
            .Single(storypoint => !seededIds.Contains(storypoint.Id));
        added.KeypointId.Should().Be(request.KeypointId);
        added.Kind.Should().Be(request.Kind);
        added.Name.Should().Be(request.Name);
        added.Story.Should().Be(request.Story);
        added.Location.Should().Be(new Coordinate(request.Location.Latitude, request.Location.Longitude));
        added.RadiusMeters.Should().Be(request.RadiusMeters);
    }

    [Fact]
    public async Task Author_changes_all_data_of_a_storypoint_of_a_published_tour_that_has_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = ChangedStorypoint(SoldTour.Keypoints[2].Id);

        var response = await client.PutAsJsonAsync(StorypointUrl(SoldTour.Id, SoldStorypoint.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var storypoints = assertContext.Tours.Single(tour => tour.Id == SoldTour.Id).Storypoints;
        storypoints.Select(storypoint => storypoint.Id).Should().Equal(SoldTour.Storypoints.Select(storypoint => storypoint.Id));
        var changed = storypoints.Single(storypoint => storypoint.Id == SoldStorypoint.Id);
        changed.KeypointId.Should().Be(request.KeypointId);
        changed.Kind.Should().Be(request.Kind);
        changed.Name.Should().Be(request.Name);
        changed.Story.Should().Be(request.Story);
        changed.Location.Should().Be(new Coordinate(request.Location.Latitude, request.Location.Longitude));
        changed.RadiusMeters.Should().Be(request.RadiusMeters);
    }

    [Fact]
    public async Task Author_removes_a_storypoint_of_a_published_tour_without_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == ThreePointTour.Id).Storypoints.Select(storypoint => storypoint.Id)
            .Should().Equal(ThreePointTour.Storypoints.Skip(1).Select(storypoint => storypoint.Id));
    }

    [Fact]
    public async Task Author_cannot_remove_a_storypoint_of_a_published_tour_that_has_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync(StorypointUrl(SoldTour.Id, SoldStorypoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == SoldTour.Id).Storypoints
            .Should().Contain(storypoint => storypoint.Id == SoldStorypoint.Id);
    }

    [Fact]
    public async Task Storypoint_with_a_radius_out_of_range_is_not_added()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = NewStorypoint(ThreePointTour.Keypoints[1].Id, radiusMeters: 201);

        var response = await client.PostAsJsonAsync(StorypointsUrl(ThreePointTour.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        AssertStorypointsAreUnchanged(ThreePointTour);
    }

    [Fact]
    public async Task Storypoint_is_not_changed_to_a_radius_out_of_range()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = ChangedStorypoint(ThreePointTour.Keypoints[2].Id, radiusMeters: 19);

        var response = await client.PutAsJsonAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        AssertStorypointsAreUnchanged(ThreePointTour);
    }

    [Fact]
    public async Task Explorer_cannot_add_a_storypoint_to_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsJsonAsync(StorypointsUrl(ThreePointTour.Id), NewStorypoint(ThreePointTour.Keypoints[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertStorypointsAreUnchanged(ThreePointTour);
    }

    [Fact]
    public async Task Explorer_cannot_change_a_storypoint_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id),
            ChangedStorypoint(ThreePointTour.Keypoints[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertStorypointsAreUnchanged(ThreePointTour);
    }

    [Fact]
    public async Task Explorer_cannot_remove_a_storypoint_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.DeleteAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertStorypointsAreUnchanged(ThreePointTour);
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_a_storypoint()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(StorypointsUrl(ThreePointTour.Id), NewStorypoint(ThreePointTour.Keypoints[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_storypoint()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id),
            ChangedStorypoint(ThreePointTour.Keypoints[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_storypoint()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_a_storypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(StorypointsUrl(ThreePointTour.Id), NewStorypoint(ThreePointTour.Keypoints[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_storypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id),
            ChangedStorypoint(ThreePointTour.Keypoints[1].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_storypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(StorypointUrl(ThreePointTour.Id, ThreePointStorypoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private void AssertStorypointsAreUnchanged(Tour seeded)
    {
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == seeded.Id).Storypoints.Should().BeEquivalentTo(
            seeded.Storypoints,
            options => options.ComparingByMembers<Storypoint>().WithStrictOrdering());
    }
}
