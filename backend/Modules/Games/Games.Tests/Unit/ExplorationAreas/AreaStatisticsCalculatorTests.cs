using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Xunit;

namespace Games.Tests.Unit.ExplorationAreas;

public sealed class AreaStatisticsCalculatorTests
{
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly ExplorableChallenge Quiz = new(Guid.NewGuid(), ChallengeType.Quiz, Square);
    private static readonly ExplorableChallenge SecondQuiz = new(Guid.NewGuid(), ChallengeType.Quiz, Square);
    private static readonly ExplorableChallenge Social = new(Guid.NewGuid(), ChallengeType.Social, Square);
    private static readonly ExplorableChallenge Hunt = new(Guid.NewGuid(), ChallengeType.Location, Square);
    private static readonly ExplorableChallenge QuizOutsideTheArea = new(Guid.NewGuid(), ChallengeType.Quiz, Square);
    private static readonly ExplorableChallenge[] AreaChallenges = [Quiz, Social, Hunt];
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bojan = Guid.NewGuid();
    private static readonly Guid Ceca = Guid.NewGuid();
    private static readonly DateTime Eight = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Nine = Eight.AddHours(1);
    private static readonly DateTime Ten = Eight.AddHours(2);
    private static readonly DateTime Eleven = Eight.AddHours(3);

    [Fact]
    public void Statistics_count_the_challenges_of_the_area_per_type()
    {
        var statistics = new AreaStatisticsCalculator().Calculate([Quiz, SecondQuiz, Hunt], [], []);

        statistics.ChallengesByType.Should().BeEquivalentTo([
            new ChallengeTypeCount(ChallengeType.Quiz, 2),
            new ChallengeTypeCount(ChallengeType.Social, 0),
            new ChallengeTypeCount(ChallengeType.Location, 1)
        ]);
    }

    [Fact]
    public void Statistics_count_the_players_who_discovered_at_least_one_challenge_of_the_area()
    {
        PlayerExploration[] explorations =
        [
            ExplorationOf(Ana, (Quiz, Eight)),
            ExplorationOf(Bojan, (QuizOutsideTheArea, Eight)),
            ExplorationOf(Ceca, (Social, Eight), (Hunt, Nine))
        ];

        var statistics = new AreaStatisticsCalculator().Calculate(AreaChallenges, explorations, []);

        statistics.DiscoveringPlayerCount.Should().Be(2);
    }

    [Fact]
    public void Statistics_give_the_share_of_players_who_conquered_the_area_among_those_who_started_it()
    {
        PlayerExploration[] explorations =
        [
            ExplorationOf(Ana, (Quiz, Eight)),
            ExplorationOf(Ceca, (Quiz, Eight), (Social, Eight), (Hunt, Eight))
        ];
        ChallengeCompletion[] completions =
        [
            Solved(Bojan, Hunt, Nine),
            Solved(Ceca, Quiz, Nine), Solved(Ceca, Social, Ten), Solved(Ceca, Hunt, Eleven)
        ];

        var statistics = new AreaStatisticsCalculator().Calculate(AreaChallenges, explorations, completions);

        statistics.ConqueredPercentage.Should().BeApproximately(100.0 / 3, 0.001);
    }

    [Fact]
    public void Statistics_average_the_time_from_discovering_a_challenge_to_solving_it()
    {
        PlayerExploration[] explorations =
        [
            ExplorationOf(Ana, (Quiz, Eight)),
            ExplorationOf(Bojan, (Hunt, Eleven)),
            ExplorationOf(Ceca, (Social, Nine))
        ];
        ChallengeCompletion[] completions =
        [
            Solved(Ana, Quiz, Ten),
            Solved(Bojan, Hunt, Eight),
            Solved(Ceca, Social, Ten)
        ];

        var statistics = new AreaStatisticsCalculator().Calculate(AreaChallenges, explorations, completions);

        statistics.AverageTimeToSolve.Should().Be(TimeSpan.FromMinutes(90));
    }

    [Fact]
    public void Statistics_name_the_challenge_that_players_discover_most_but_solve_least()
    {
        PlayerExploration[] explorations =
        [
            ExplorationOf(Ana, (Quiz, Eight), (Social, Eight)),
            ExplorationOf(Bojan, (Quiz, Eight)),
            ExplorationOf(Ceca, (Quiz, Eight), (Hunt, Eight))
        ];
        ChallengeCompletion[] completions = [Solved(Ana, Quiz, Nine), Solved(Ceca, Hunt, Nine)];

        var statistics = new AreaStatisticsCalculator().Calculate(AreaChallenges, explorations, completions);

        statistics.MostDiscoveredLeastSolved.Should().Be(new ChallengeSolveRate(Quiz.Id, 3, 1));
    }

    [Fact]
    public void Statistics_of_an_area_nobody_has_started_have_no_shares_or_times()
    {
        var statistics = new AreaStatisticsCalculator().Calculate(AreaChallenges, [], []);

        statistics.DiscoveringPlayerCount.Should().Be(0);
        statistics.ConqueredPercentage.Should().BeNull();
        statistics.AverageTimeToSolve.Should().BeNull();
        statistics.MostDiscoveredLeastSolved.Should().BeNull();
    }

    private static PlayerExploration ExplorationOf(Guid playerId, params (ExplorableChallenge Challenge, DateTime At)[] discoveries)
    {
        var exploration = new PlayerExploration(playerId);
        foreach (var (challenge, at) in discoveries)
        {
            exploration.Discover(challenge.Location, [challenge], at);
        }
        return exploration;
    }

    private static ChallengeCompletion Solved(Guid playerId, ExplorableChallenge challenge, DateTime at)
    {
        return new ChallengeCompletion(playerId, challenge.Id, challenge.Type, at, 10);
    }
}
