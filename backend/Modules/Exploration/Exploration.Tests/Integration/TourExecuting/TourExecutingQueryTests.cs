using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Exploration.Application.TourExecuting;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Infrastructure.Persistence;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingQueryTests : BaseIntegrationTest
{
    public TourExecutingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    private static string CollectionUrl(TourExecution execution) =>
        $"/api/exploration/tour-executions/{execution.Id}/collection";

    private static string TourCollectionUrl(Tour tour) =>
        $"/api/exploration/tour-executions/tours/{tour.Id}/collection";

    private void SeedWithout(TourExecution execution) =>
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All.Where(entity => !ReferenceEquals(entity, execution)));

    private static DiscoveredStorypointDto Discovered(Storypoint storypoint) =>
        new(storypoint.Id, storypoint.Name, storypoint.Story, new CoordinateDto(storypoint.Location.Latitude, storypoint.Location.Longitude));

    [Fact]
    public async Task Session_view_does_not_reveal_the_secrets_of_unreached_keypoints()
    {
        var execution = TourExecutionSeed.ExplorersHalfwayIronGate;
        var reached = TourSeed.PublishedIronGate.Keypoints[0];
        var unreached = TourSeed.PublishedIronGate.Keypoints[1];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var session = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{execution.Id}", JsonOptions);

        session!.Keypoints.Should().ContainSingle(keypoint => keypoint.Id == reached.Id)
            .Which.Secret.Should().Be(reached.Secret);
        session.Keypoints.Should().ContainSingle(keypoint => keypoint.Id == unreached.Id)
            .Which.Secret.Should().BeNull();
        session.NextKeypointId.Should().Be(unreached.Id);
    }

    // TrailActiveAtFirst stands at the first keypoint: it discovered the storypoint there, sees the
    // one on the way to the second keypoint, and must not learn of the two further ones. The seed has
    // no ended sessions here, because a tourist also sees what they found in those.
    [Fact]
    public async Task Session_view_shows_the_recorded_stories_and_gives_only_the_location_of_a_visible_undiscovered_storypoint()
    {
        var execution = TourExecutionSeed.TrailActiveAtFirst;
        var tour = TourSeed.PublishedThreePointTrail;
        var atSecond = tour.Storypoints[0];
        var onTheWayToThird = tour.Storypoints[1];
        var discovered = tour.Storypoints[2];
        var visible = tour.Storypoints[3];
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All
            .Where(entity => entity is not TourExecution { Status: not TourExecutionStatus.Active }));
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var body = await client.GetStringAsync($"/api/exploration/tour-executions/{execution.Id}");

        var session = JsonSerializer.Deserialize<TourExecutionDto>(body, JsonOptions)!;
        session.Keypoints.Select(keypoint => keypoint.LegStory)
            .Should().Equal(null, tour.Keypoints[1].LegStory, null);
        session.DiscoveredStorypoints.Should().Equal(new DiscoveredStorypointDto(
            discovered.Id, discovered.Name, discovered.Story, new CoordinateDto(discovered.Location.Latitude, discovered.Location.Longitude)));
        session.UndiscoveredStorypointLocations.Should().Equal(
            new CoordinateDto(visible.Location.Latitude, visible.Location.Longitude));
        body.Should().NotContain(visible.Id.ToString()).And.NotContain(visible.Name).And.NotContain(visible.Story);
        body.Should().NotContain(atSecond.Id.ToString()).And.NotContain(atSecond.Name).And.NotContain(atSecond.Story);
        body.Should().NotContain(onTheWayToThird.Id.ToString());
        body.Should().NotContain(tour.Keypoints[2].LegStory);
    }

    // This session found the storypoints with indexes 3 and 1; the two ended ones also found 4 and 2.
    [Fact]
    public async Task New_session_shows_the_storypoints_found_in_the_tourists_ended_sessions_but_not_as_its_own()
    {
        var storypoints = TourSeed.PublishedSoldTrail.Storypoints;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var session = await client.GetFromJsonAsync<TourExecutionDto>(
            $"/api/exploration/tour-executions/{TourExecutionSeed.SecondExplorersTwoThirdsSoldTrail.Id}", JsonOptions);

        session!.DiscoveredStorypoints.Should().Equal(Discovered(storypoints[3]), Discovered(storypoints[1]));
        session.EarlierStorypoints.Should().Equal(Discovered(storypoints[4]), Discovered(storypoints[2]));
        session.UndiscoveredStorypointLocations.Should().Equal(
            new CoordinateDto(storypoints[0].Location.Latitude, storypoints[0].Location.Longitude));
    }

    // The ended sessions of this tour belong to the other tourist.
    [Fact]
    public async Task Session_does_not_show_what_another_tourist_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var session = await client.GetFromJsonAsync<TourExecutionDto>(
            $"/api/exploration/tour-executions/{TourExecutionSeed.ExplorersTwoThirdsSoldTrail.Id}", JsonOptions);

        session!.EarlierStorypoints.Should().BeEmpty();
    }

    [Fact]
    public async Task Another_tourist_cannot_read_the_session()
    {
        var execution = TourExecutionSeed.TrailActiveAtFirst;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tour-executions/{execution.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_completed_session_reports_its_finish_time_and_the_required_keypoints_at_completion()
    {
        var execution = TourExecutionSeed.TrailCompleted;
        using var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var session = await client.GetFromJsonAsync<TourExecutionDto>($"/api/exploration/tour-executions/{execution.Id}", JsonOptions);

        session!.EndedAt.Should().BeCloseTo(execution.EndedAt!.Value, TimeSpan.FromMicroseconds(1));
        session.RequiredKeypointCountAtCompletion.Should().Be(execution.RequiredKeypointCountAtCompletion);
    }

    [Fact]
    public async Task History_contains_only_the_owners_completed_sessions_including_archived_tours()
    {
        var touristId = WellKnownUsers.SecondExplorer;
        using var client = Factory.CreateClientFor(touristId, "explorer");
        var expected = TourExecutionSeed.All
            .Where(session => session.TouristId == touristId && session.Status == TourExecutionStatus.Completed)
            .OrderByDescending(session => session.EndedAt).ThenByDescending(session => session.Id).ToArray();

        var history = await client.GetFromJsonAsync<PageResult<CompletedTourExecutionDto>>(
            "/api/exploration/tour-executions/completed", JsonOptions);

        history!.TotalCount.Should().Be(expected.Length);
        history.Items.Select(session => session.Id).Should().Equal(expected.Select(session => session.Id));
        history.Items.Should().Contain(session =>
            session.Id == TourExecutionSeed.OrchardsCompleted.Id && session.TourName == TourSeed.ArchivedOrchards.Name);
    }

    [Fact]
    public async Task History_can_open_an_older_page_of_completed_sessions()
    {
        var touristId = WellKnownUsers.SecondExplorer;
        using var client = Factory.CreateClientFor(touristId, "explorer");
        var expected = TourExecutionSeed.All
            .Where(session => session.TouristId == touristId && session.Status == TourExecutionStatus.Completed)
            .OrderByDescending(session => session.EndedAt).ThenByDescending(session => session.Id).ToArray();

        var history = await client.GetFromJsonAsync<PageResult<CompletedTourExecutionDto>>(
            "/api/exploration/tour-executions/completed?page=2&pageSize=1", JsonOptions);

        history!.TotalCount.Should().Be(expected.Length);
        history.Items.Should().ContainSingle(session => session.Id == expected[1].Id);
    }

    // The session reached only the first keypoint, so the leg to the third one stayed closed.
    [Fact]
    public async Task Collection_of_an_abandoned_session_holds_only_its_recorded_stories_in_the_order_of_the_tour()
    {
        var execution = TourExecutionSeed.SoldTrailAbandonedAtFirst;
        var tour = TourSeed.PublishedSoldTrail;
        SeedWithout(TourExecutionSeed.SoldTrailCompleted);
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var collection = await client.GetFromJsonAsync<StoryCollectionDto>(CollectionUrl(execution), JsonOptions);

        collection!.TourName.Should().Be(tour.Name);
        collection.Status.Should().Be(TourExecutionStatus.Abandoned);
        collection.DiscoveredStorypointCount.Should().Be(execution.DiscoveredStorypoints.Count);
        collection.StorypointCount.Should().Be(tour.Storypoints.Count);
        collection.Keypoints.Select(keypoint => keypoint.Id).Should().Equal(tour.Keypoints[0].Id, tour.Keypoints[1].Id);
        collection.Keypoints.Select(keypoint => keypoint.Name).Should().Equal(tour.Keypoints[0].Name, tour.Keypoints[1].Name);
        collection.Keypoints.Select(keypoint => keypoint.LegStory).Should().Equal(tour.Keypoints[0].LegStory, tour.Keypoints[1].LegStory);
        collection.Keypoints[0].OnTheWayStorypoints.Should().Equal(Discovered(tour.Storypoints[4]));
        collection.Keypoints[0].AtKeypointStorypoints.Should().Equal(Discovered(tour.Storypoints[3]), Discovered(tour.Storypoints[2]));
        collection.Keypoints[1].OnTheWayStorypoints.Should().BeEmpty();
        collection.Keypoints[1].AtKeypointStorypoints.Should().BeEmpty();
    }

    // Looked for in the response itself. The seeded texts have ASCII letters only, because JSON may
    // escape the others.
    [Fact]
    public async Task Collection_reveals_nothing_of_undiscovered_storypoints_and_unrecorded_leg_stories()
    {
        var execution = TourExecutionSeed.SoldTrailAbandonedAtFirst;
        var tour = TourSeed.PublishedSoldTrail;
        var undiscovered = tour.Storypoints.Where(storypoint => !execution.HasDiscovered(storypoint.Id)).ToList();
        SeedWithout(TourExecutionSeed.SoldTrailCompleted);
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var body = await client.GetStringAsync(CollectionUrl(execution));

        body.Should().Contain(tour.Keypoints[1].LegStory);
        body.Should().NotContainAny(undiscovered.Select(storypoint => storypoint.Id.ToString()));
        body.Should().NotContainAny(undiscovered.Select(storypoint => storypoint.Name));
        body.Should().NotContainAny(undiscovered.Select(storypoint => storypoint.Story));
        body.Should().NotContain(tour.Keypoints[2].LegStory);
    }

    // The completed session ended before the abandoned one, and both found the storypoint with index 3.
    [Fact]
    public async Task Collection_of_a_session_also_holds_what_was_found_in_the_sessions_that_ended_before_it()
    {
        var storypoints = TourSeed.PublishedSoldTrail.Storypoints;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var collection = await client.GetFromJsonAsync<StoryCollectionDto>(
            CollectionUrl(TourExecutionSeed.SoldTrailAbandonedAtFirst), JsonOptions);

        collection!.Status.Should().Be(TourExecutionStatus.Abandoned);
        collection.DiscoveredStorypointCount.Should().Be(4);
        collection.Keypoints.Should().HaveCount(3);
        collection.Keypoints[0].OnTheWayStorypoints.Should().Equal(Discovered(storypoints[4]));
        collection.Keypoints[0].AtKeypointStorypoints.Should().Equal(Discovered(storypoints[3]), Discovered(storypoints[2]));
        collection.Keypoints[1].AtKeypointStorypoints.Should().Equal(Discovered(storypoints[1]));
    }

    [Fact]
    public async Task Collection_of_a_session_holds_nothing_found_only_after_it_ended()
    {
        var storypoints = TourSeed.PublishedSoldTrail.Storypoints;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var collection = await client.GetFromJsonAsync<StoryCollectionDto>(
            CollectionUrl(TourExecutionSeed.SoldTrailCompleted), JsonOptions);

        collection!.DiscoveredStorypointCount.Should().Be(2);
        collection.Keypoints[0].OnTheWayStorypoints.Should().BeEmpty();
        collection.Keypoints[0].AtKeypointStorypoints.Should().Equal(Discovered(storypoints[3]));
    }

    [Fact]
    public async Task Active_session_has_no_collection_to_read()
    {
        var execution = TourExecutionSeed.SecondExplorersTwoThirdsSoldTrail;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(CollectionUrl(execution));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Another_tourist_cannot_read_the_collection()
    {
        var execution = TourExecutionSeed.SoldTrailAbandonedAtFirst;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(CollectionUrl(execution));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Collection_of_a_completed_session_on_an_archived_tour_without_stories_is_empty()
    {
        var execution = TourExecutionSeed.OrchardsCompleted;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var collection = await client.GetFromJsonAsync<StoryCollectionDto>(CollectionUrl(execution), JsonOptions);

        collection!.Status.Should().Be(TourExecutionStatus.Completed);
        collection.DiscoveredStorypointCount.Should().Be(0);
        collection.StorypointCount.Should().Be(0);
        collection.Keypoints.Should().BeEmpty();
    }

    // The completed session ended first and the abandoned one last; both found the storypoint with
    // index 3, and no ended session found the one with index 0.
    [Fact]
    public async Task Collection_of_a_tour_joins_all_ended_sessions_and_counts_each_storypoint_once()
    {
        var tour = TourSeed.PublishedSoldTrail;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var collection = await client.GetFromJsonAsync<TourStoryCollectionDto>(TourCollectionUrl(tour), JsonOptions);

        collection!.TourName.Should().Be(tour.Name);
        collection.LastCompletedExecutionId.Should().Be(TourExecutionSeed.SoldTrailCompleted.Id);
        collection.DiscoveredStorypointCount.Should().Be(4);
        collection.StorypointCount.Should().Be(tour.Storypoints.Count);
        collection.Keypoints.Select(keypoint => keypoint.LegStory).Should().Equal(tour.Keypoints.Select(keypoint => keypoint.LegStory));
        collection.Keypoints[0].OnTheWayStorypoints.Should().Equal(Discovered(tour.Storypoints[4]));
        collection.Keypoints[0].AtKeypointStorypoints.Should().Equal(Discovered(tour.Storypoints[3]), Discovered(tour.Storypoints[2]));
        collection.Keypoints[1].OnTheWayStorypoints.Should().BeEmpty();
        collection.Keypoints[1].AtKeypointStorypoints.Should().Equal(Discovered(tour.Storypoints[1]));
    }

    [Fact]
    public async Task Collection_of_a_tour_that_was_only_abandoned_has_no_completed_session()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var collection = await client.GetFromJsonAsync<TourStoryCollectionDto>(
            TourCollectionUrl(TourSeed.PublishedBelgradeFortress), JsonOptions);

        collection!.LastCompletedExecutionId.Should().BeNull();
    }

    // This tourist's session is still active; the ended sessions of the same tour are another tourist's.
    [Fact]
    public async Task Tourist_without_an_ended_session_has_no_collection_of_the_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(TourCollectionUrl(TourSeed.PublishedSoldTrail));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Purchased_tour_with_an_active_session_also_has_a_collection_of_the_ended_ones()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var tours = await client.GetFromJsonAsync<List<PurchasedTourDto>>(
            "/api/exploration/tour-executions/purchased-tours", JsonOptions);

        var purchased = tours!.Single(tour => tour.Id == TourSeed.PublishedSoldTrail.Id);
        purchased.ActiveExecutionId.Should().Be(TourExecutionSeed.SecondExplorersTwoThirdsSoldTrail.Id);
        purchased.HasStoryCollection.Should().BeTrue();
    }

    [Fact]
    public async Task Purchased_tour_with_only_an_active_session_has_no_collection()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var tours = await client.GetFromJsonAsync<List<PurchasedTourDto>>(
            "/api/exploration/tour-executions/purchased-tours", JsonOptions);

        tours!.Single(tour => tour.Id == TourSeed.PublishedIronGate.Id).HasStoryCollection.Should().BeFalse();
    }

    [Fact]
    public async Task Bought_tour_stays_among_the_purchased_ones_after_the_author_archives_it()
    {
        Factory.Reseed<PaymentDbContext>([.. PurchaseSeed.All, PurchaseSeed.ArchivedOrchardsBought]);
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var tours = await client.GetFromJsonAsync<List<PurchasedTourDto>>(
            "/api/exploration/tour-executions/purchased-tours", JsonOptions);

        tours!.Select(tour => tour.Id).Should().BeEquivalentTo(
            [TourSeed.PublishedSoldTrail.Id, TourSeed.ArchivedOrchards.Id, TourSeed.PublishedVenueTrail.Id]);
        var archived = tours!.Single(tour => tour.Id == TourSeed.ArchivedOrchards.Id);
        archived.Status.Should().Be(TourStatus.Archived);
        archived.HasStoryCollection.Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_visitors_cannot_read_session_history()
    {
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/api/exploration/tour-executions/completed");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
