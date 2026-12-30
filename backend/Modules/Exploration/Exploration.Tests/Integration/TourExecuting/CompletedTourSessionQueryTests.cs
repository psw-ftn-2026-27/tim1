using Exploration.Contracts;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class CompletedTourSessionQueryTests : BaseIntegrationTest
{
    public CompletedTourSessionQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Repeated_tour_reports_the_requested_completion_and_the_first_completion_for_the_reward()
    {
        var tour = TourSeed.PublishedThreePointTrail;
        var first = TourExecutionSeed.TrailCompleted;
        var repeat = TourExecutionSeed.TrailCompletedAgain;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var result = await explorationApi.GetCompletedTourSessionAsync(WellKnownUsers.SecondExplorer, repeat.Id);

        result.Should().NotBeNull();
        result!.SessionId.Should().Be(repeat.Id);
        result.TourId.Should().Be(tour.Id);
        result.TourName.Should().Be(tour.Name);
        result.CompletedAt.Should().BeCloseTo(repeat.EndedAt!.Value, TimeSpan.FromMicroseconds(1));
        result.FirstCompletedSessionId.Should().Be(first.Id);
        result.FirstCompletedSessionRequiredKeypointCount.Should().Be(first.RequiredKeypointCountAtCompletion);
    }

    [Fact]
    public async Task Completions_at_the_same_time_are_ordered_by_session_id()
    {
        var sessions = new[] { TourExecutionSeed.OrchardsCompleted, TourExecutionSeed.OrchardsCompletedAtSameTime };
        var firstId = sessions.Min(session => session.Id);
        var lastId = sessions.Max(session => session.Id);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var result = await explorationApi.GetCompletedTourSessionAsync(WellKnownUsers.SecondExplorer, lastId);

        result.Should().NotBeNull();
        result!.SessionId.Should().Be(lastId);
        result.FirstCompletedSessionId.Should().Be(firstId);
    }

    public static TheoryData<Guid, Guid> UnavailableSessions => new()
    {
        { WellKnownUsers.Explorer, TourExecutionSeed.TrailCompleted.Id },
        { WellKnownUsers.SecondExplorer, TourExecutionSeed.TrailActiveAtFirst.Id },
        { WellKnownUsers.SecondExplorer, TourExecutionSeed.TrailAbandonedAfterFirst.Id },
        { WellKnownUsers.SecondExplorer, Guid.Empty }
    };

    [Theory]
    [MemberData(nameof(UnavailableSessions))]
    public async Task Only_an_owned_completed_session_is_available(Guid userId, Guid sessionId)
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var result = await explorationApi.GetCompletedTourSessionAsync(userId, sessionId);

        result.Should().BeNull();
    }
}
