using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourExecuting;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingCommandTests : BaseIntegrationTest
{
    private const string ExecutionsUrl = "/api/exploration/tour-executions";

    public TourExecutingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Position_check_near_a_keypoint_records_it_as_reached()
    {
        var execution = TourExecutionSeed.ExplorersFreshBelgradeFortress;
        var keypoint = TourSeed.PublishedBelgradeFortress.Keypoints[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ExecutionsUrl}/{execution.Id}/position-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourExecutions.Single(candidate => candidate.Id == execution.Id);
        stored.ReachedKeypoints.Should().ContainSingle(reached => reached.KeypointId == keypoint.Id);
        stored.LastActivityAt.Should().BeAfter(execution.LastActivityAt);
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
}
