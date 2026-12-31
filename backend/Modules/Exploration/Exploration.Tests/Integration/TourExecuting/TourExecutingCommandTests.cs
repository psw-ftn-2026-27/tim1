using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourExecuting;
using Exploration.Application.Tours;
using Exploration.Domain.TourBookings;
using Exploration.Domain.TourExecutions;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingCommandTests : BaseIntegrationTest
{
    private const string ExecutionsUrl = "/api/exploration/tour-executions";

    public TourExecutingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Position_check_near_a_keypoint_records_it_with_the_story_of_the_next_leg_and_the_storypoint_next_to_it()
    {
        var execution = TourExecutionSeed.ExplorersFreshBelgradeFortress;
        var keypoint = TourSeed.PublishedBelgradeFortress.Keypoints[0];
        var nextKeypoint = TourSeed.PublishedBelgradeFortress.Keypoints[1];
        var storypoint = TourSeed.PublishedBelgradeFortress.Storypoints[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ExecutionsUrl}/{execution.Id}/position-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == execution.Id);
        stored.ReachedKeypoints.Should().ContainSingle(reached => reached.KeypointId == keypoint.Id);
        stored.RecordedLegStories.Should().ContainSingle(recorded => recorded.KeypointId == nextKeypoint.Id);
        stored.DiscoveredStorypoints.Should().ContainSingle(discovered => discovered.StorypointId == storypoint.Id);
        stored.LastActivityAt.Should().BeAfter(execution.LastActivityAt);
    }

    [Fact]
    public async Task Position_check_of_an_abandoned_session_is_rejected_and_nothing_is_recorded()
    {
        var execution = TourExecutionSeed.ExplorersAbandonedBelgradeFortress;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ExecutionsUrl}/{execution.Id}/position-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == execution.Id);
        stored.ReachedKeypoints.Should().BeEmpty();
        stored.RecordedLegStories.Should().BeEmpty();
        stored.DiscoveredStorypoints.Should().BeEmpty();
        stored.LastActivityAt.Should().BeCloseTo(execution.LastActivityAt, TimeSpan.FromMicroseconds(1));
    }

    [Fact]
    public async Task Position_check_without_a_saved_position_is_rejected_and_nothing_is_recorded()
    {
        var execution = TourExecutionSeed.TrailActiveAtFirst;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync($"{ExecutionsUrl}/{execution.Id}/position-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == execution.Id);
        stored.ReachedKeypoints.Should().HaveCount(execution.ReachedKeypoints.Count);
        stored.RecordedLegStories.Should().HaveCount(execution.RecordedLegStories.Count);
        stored.DiscoveredStorypoints.Should().HaveCount(execution.DiscoveredStorypoints.Count);
        stored.LastActivityAt.Should().BeCloseTo(execution.LastActivityAt, TimeSpan.FromMicroseconds(1));
    }

    [Fact]
    public async Task Starting_a_purchased_tour_stores_a_session_with_the_story_of_the_way_to_the_first_keypoint()
    {
        Factory.Reseed<PaymentDbContext>([.. PurchaseSeed.All, PurchaseSeed.MonasteriesBoughtWithoutSession]);
        var tour = TourSeed.PublishedMonasteries;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new StartTourExecutionDto(tour.Id);

        var response = await client.PostAsJsonAsync(ExecutionsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var executionId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == executionId);
        stored.TouristId.Should().Be(WellKnownUsers.Explorer);
        stored.TourId.Should().Be(tour.Id);
        stored.Status.Should().Be(TourExecutionStatus.Active);
        stored.RecordedLegStories.Should().ContainSingle(recorded => recorded.KeypointId == tour.Keypoints[0].Id);
    }

    [Fact]
    public async Task Completing_after_all_keypoints_are_reached_closes_the_session()
    {
        var execution = TourExecutionSeed.ExplorersAllReachedLakeside;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ExecutionsUrl}/{execution.Id}/complete", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == execution.Id);
        stored.Status.Should().Be(TourExecutionStatus.Completed);
        stored.EndedAt.Should().NotBeNull();
        stored.RequiredKeypointCountAtCompletion.Should().Be(TourSeed.PublishedLakeside.Keypoints.Count);
    }

    [Fact]
    public async Task Concurrent_starts_cannot_create_two_active_sessions_of_the_same_tour()
    {
        Factory.Reseed<PaymentDbContext>([.. PurchaseSeed.All, PurchaseSeed.MonasteriesBoughtWithoutSession]);
        var touristId = WellKnownUsers.Explorer;
        var tourId = TourSeed.PublishedMonasteries.Id;
        using var client = Factory.CreateClientFor(touristId, "explorer");
        using var otherTab = Factory.CreateClientFor(touristId, "explorer");
        var request = new StartTourExecutionDto(tourId);

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync(ExecutionsUrl, request), otherTab.PostAsJsonAsync(ExecutionsUrl, request));

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.BadRequest]);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.TourExecutions.Where(execution => execution.TourId == tourId && execution.TouristId == touristId)
            .Should().ContainSingle(execution => execution.Status == TourExecutionStatus.Active);
    }

    [Fact]
    public async Task Concurrent_completion_and_abandonment_leave_only_one_final_outcome()
    {
        var execution = TourExecutionSeed.ExplorersAllReachedLakeside;
        using var client = Factory.CreateClientFor(execution.TouristId, "explorer");
        using var otherTab = Factory.CreateClientFor(execution.TouristId, "explorer");

        var responses = await Task.WhenAll(
            client.PostAsync($"{ExecutionsUrl}/{execution.Id}/complete", null),
            otherTab.PostAsync($"{ExecutionsUrl}/{execution.Id}/abandon", null));

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == execution.Id);
        var completed = responses[0].StatusCode == HttpStatusCode.NoContent;
        stored.Status.Should().Be(completed ? TourExecutionStatus.Completed : TourExecutionStatus.Abandoned);
        stored.EndedAt.Should().NotBeNull();
        stored.RequiredKeypointCountAtCompletion.Should().Be(completed ? TourSeed.PublishedLakeside.Keypoints.Count : null);
    }

    [Fact]
    public async Task Starting_a_tour_that_was_not_purchased_is_rejected_and_no_session_is_stored()
    {
        var tour = TourSeed.PublishedVineyards;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new StartTourExecutionDto(tour.Id);
        int countBefore;
        using (var arrangeContext = Factory.CreateContext<ExplorationDbContext>())
        {
            countBefore = arrangeContext.TourExecutions.Count(execution => execution.TourId == tour.Id);
        }

        var response = await client.PostAsJsonAsync(ExecutionsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.TourExecutions.Count(execution => execution.TourId == tour.Id).Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_start_a_tour()
    {
        var client = Factory.CreateClient();
        var request = new StartTourExecutionDto(TourSeed.PublishedVineyards.Id);

        var response = await client.PostAsJsonAsync(ExecutionsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new StartTourExecutionDto(TourSeed.PublishedVineyards.Id);

        var response = await client.PostAsJsonAsync(ExecutionsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_check_a_position()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.ExplorersFreshBelgradeFortress.Id}/position-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.ExplorersFreshBelgradeFortress.Id}/position-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_complete_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.ExplorersAllReachedLakeside.Id}/complete", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_complete_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.ExplorersAllReachedLakeside.Id}/complete", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_abandon_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.ExplorersFreshBelgradeFortress.Id}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_abandon_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.ExplorersFreshBelgradeFortress.Id}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Starting_a_session_of_a_booked_tour_records_that_the_session_started()
    {
        var booking = TourBookingSeed.ExplorersToday;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(ExecutionsUrl, new StartTourExecutionDto(TourSeed.PublishedVenueTrail.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.TourBookings.Single(stored => stored.Id == booking.Id).SessionStarted.Should().BeTrue();
    }

    [Fact]
    public async Task Abandoning_a_session_cancels_the_notices_of_the_venues_the_tourist_has_not_reached()
    {
        var booking = TourBookingSeed.SecondExplorersToday;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync($"{ExecutionsUrl}/{TourExecutionSeed.SecondExplorersVenueTrailAtFirst.Id}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.TourBookings.Single(stored => stored.Id == booking.Id).Notices.Select(notice => notice.Status)
            .Should().Equal(NoticeStatus.Pending, NoticeStatus.Cancelled);
    }
}
