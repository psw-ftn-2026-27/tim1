using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourExecuting;
using Exploration.Domain.TourExecutions;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingQueryTests : BaseIntegrationTest
{
    public TourExecutingQueryTests(ExplorationApiFactory factory) : base(factory) { }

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

    [Fact]
    public async Task Anonymous_visitors_cannot_read_session_history()
    {
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/api/exploration/tour-executions/completed");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
