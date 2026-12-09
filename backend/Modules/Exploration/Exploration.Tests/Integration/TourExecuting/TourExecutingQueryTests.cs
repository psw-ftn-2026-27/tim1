using System.Net.Http.Json;
using Exploration.Application.TourExecuting;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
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
}
