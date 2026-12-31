using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourExecutionStarterTests
{
    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Coordinate StartPosition = new(45.0, 19.0);

    [Fact]
    public void Tour_that_the_tourist_has_not_purchased_cannot_be_started()
    {
        var starter = new TourExecutionStarter();

        var starting = () => starter.Start(WellKnownUsers.Explorer, TourId, StartPosition, false, [], []);

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_active_session_of_the_same_tour_cannot_be_started()
    {
        var starter = new TourExecutionStarter();
        var active = starter.Start(WellKnownUsers.Explorer, TourId, StartPosition, true, [], []);

        var starting = () => starter.Start(WellKnownUsers.Explorer, TourId, StartPosition, true, [active], []);

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_session_of_the_same_tour_is_started_when_the_previous_ones_were_completed_or_abandoned()
    {
        var starter = new TourExecutionStarter();
        var completed = starter.Start(WellKnownUsers.Explorer, TourId, StartPosition, true, [], []);
        completed.Complete([]);
        var abandoned = starter.Start(WellKnownUsers.Explorer, TourId, StartPosition, true, [completed], []);
        abandoned.Abandon();

        var execution = starter.Start(WellKnownUsers.Explorer, TourId, StartPosition, true, [completed, abandoned], []);

        execution.Status.Should().Be(TourExecutionStatus.Active);
        execution.TouristId.Should().Be(WellKnownUsers.Explorer);
        execution.TourId.Should().Be(TourId);
        execution.StartPosition.Should().Be(StartPosition);
    }
}
