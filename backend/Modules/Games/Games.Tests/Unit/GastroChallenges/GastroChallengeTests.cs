using FluentAssertions;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class GastroChallengeTests
{
    private static readonly DateTime Publication = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = Publication.AddDays(7);
    private static readonly ChallengeArea Area = new(new Location(45.2551, 19.8451), 3000);
    private static readonly ChallengePeriod Period = new(Publication, End);

    [Theory]
    [InlineData("", "Burek", "Novi Sad")]
    [InlineData("Najbolji burek", " ", "Novi Sad")]
    [InlineData("Najbolji burek", "Burek", "")]
    public void Challenge_without_a_name_dish_or_city_is_not_created(string name, string dish, string city)
    {
        var creation = () => new GastroChallenge(name, dish, city, Area, Period);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_is_ongoing_from_the_moment_it_is_published()
    {
        var challenge = PublishedChallenge();

        var isOngoing = challenge.IsOngoingAt(Publication);

        isOngoing.Should().BeTrue();
    }

    [Fact]
    public void Challenge_is_ongoing_just_before_its_end()
    {
        var challenge = PublishedChallenge();

        var isOngoing = challenge.IsOngoingAt(End.AddTicks(-1));

        isOngoing.Should().BeTrue();
    }

    [Fact]
    public void Challenge_is_over_at_the_moment_of_its_end()
    {
        var challenge = PublishedChallenge();

        var isOngoing = challenge.IsOngoingAt(End);

        isOngoing.Should().BeFalse();
    }

    private static GastroChallenge PublishedChallenge()
    {
        return new GastroChallenge("Najbolji burek", "Burek", "Novi Sad", Area, Period);
    }
}
