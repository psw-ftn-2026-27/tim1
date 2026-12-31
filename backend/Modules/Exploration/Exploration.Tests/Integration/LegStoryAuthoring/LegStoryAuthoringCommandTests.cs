using System.Net;
using System.Net.Http.Json;
using Exploration.Application.LegStoryAuthoring;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.LegStoryAuthoring;

public class LegStoryAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly Guid ThreePointId = TourSeed.PublishedThreePointTrail.Id;
    private static readonly Guid ThreePointKeypointId = TourSeed.PublishedThreePointTrail.Keypoints[1].Id;
    private static readonly Guid SoldId = TourSeed.PublishedSoldTrail.Id;
    private static readonly Guid SoldKeypointId = TourSeed.PublishedSoldTrail.Keypoints[1].Id;

    public LegStoryAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    private static string LegStoryUrl(Guid tourId, Guid keypointId) =>
        $"/api/exploration/tours/{tourId}/keypoints/{keypointId}/leg-story";

    [Fact]
    public async Task Author_changes_a_leg_story_of_a_published_tour_that_has_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new SetLegStoryDto("Izmenjena priča deonice.");

        var response = await client.PutAsJsonAsync(LegStoryUrl(SoldId, SoldKeypointId), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == SoldId).Keypoints.Select(keypoint => keypoint.LegStory)
            .Should().Equal(TourSeed.PublishedSoldTrail.Keypoints[0].LegStory, request.Story, TourSeed.PublishedSoldTrail.Keypoints[2].LegStory);
    }

    [Fact]
    public async Task Author_removes_a_leg_story_of_a_published_tour_without_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == ThreePointId).Keypoints.Single(keypoint => keypoint.Id == ThreePointKeypointId)
            .LegStory.Should().BeNull();
    }

    [Fact]
    public async Task Author_cannot_remove_a_leg_story_of_a_published_tour_that_has_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync(LegStoryUrl(SoldId, SoldKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == SoldId).Keypoints.Single(keypoint => keypoint.Id == SoldKeypointId)
            .LegStory.Should().Be(TourSeed.PublishedSoldTrail.Keypoints[1].LegStory);
    }

    [Fact]
    public async Task Leg_story_is_not_replaced_with_an_empty_text()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId), new SetLegStoryDto("   "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == ThreePointId).Keypoints.Single(keypoint => keypoint.Id == ThreePointKeypointId)
            .LegStory.Should().Be(TourSeed.PublishedThreePointTrail.Keypoints[1].LegStory);
    }

    [Fact]
    public async Task Explorer_cannot_write_a_leg_story_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId), new SetLegStoryDto("Tuđa priča."));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == ThreePointId).Keypoints.Single(keypoint => keypoint.Id == ThreePointKeypointId)
            .LegStory.Should().Be(TourSeed.PublishedThreePointTrail.Keypoints[1].LegStory);
    }

    [Fact]
    public async Task Explorer_cannot_remove_a_leg_story_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.DeleteAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Tours.Single(tour => tour.Id == ThreePointId).Keypoints.Single(keypoint => keypoint.Id == ThreePointKeypointId)
            .LegStory.Should().Be(TourSeed.PublishedThreePointTrail.Keypoints[1].LegStory);
    }

    [Fact]
    public async Task Anonymous_user_cannot_write_a_leg_story()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId), new SetLegStoryDto("Nova priča."));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_leg_story()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_write_a_leg_story()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId), new SetLegStoryDto("Nova priča."));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_leg_story()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(LegStoryUrl(ThreePointId, ThreePointKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
