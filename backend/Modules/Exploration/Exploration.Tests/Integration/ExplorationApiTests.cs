using Exploration.Contracts;
using Exploration.Domain.TourExecutions;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration;

public sealed class ExplorationApiTests : BaseIntegrationTest
{
    public ExplorationApiTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Travel_history_holds_every_walk_of_only_that_user_and_marks_only_the_completed_ones()
    {
        var walks = TourExecutionSeed.All
            .Where(execution => execution.TouristId == WellKnownUsers.SecondExplorer)
            .ToList();
        var completedWalks = walks.Where(execution => execution.Status == TourExecutionStatus.Completed);
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var history = await api.GetTravelHistoryAsync(WellKnownUsers.SecondExplorer);

        history.Select(visit => visit.TourId).Should().BeEquivalentTo(walks.Select(execution => execution.TourId));
        history.Where(visit => visit.CompletedAt is not null).Select(visit => visit.TourId)
            .Should().BeEquivalentTo(completedWalks.Select(execution => execution.TourId));
        history.SelectMany(visit => visit.ReachedKeypoints).Select(reached => reached.KeypointId)
            .Should().BeEquivalentTo(walks.SelectMany(execution => execution.ReachedKeypoints)
                .Select(reached => reached.KeypointId));
    }
}
