using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Xunit;

namespace Games.Tests.Unit.ExplorationAreas;

public sealed class AreaProgressCalculatorTests
{
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly ExplorableChallenge Quiz = new(Guid.NewGuid(), ChallengeType.Quiz, Square);
    private static readonly ExplorableChallenge Social = new(Guid.NewGuid(), ChallengeType.Social, Square);
    private static readonly ExplorableChallenge Hunt = new(Guid.NewGuid(), ChallengeType.Location, Square);
    private static readonly ExplorableChallenge QuizOutsideTheArea = new(Guid.NewGuid(), ChallengeType.Quiz, Square);
    private static readonly Guid[] AreaChallengeIds = [Quiz.Id, Social.Id, Hunt.Id];
    private static readonly Guid PlayerId = Guid.NewGuid();
    private static readonly DateTime Eight = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Nine = Eight.AddHours(1);
    private static readonly DateTime Ten = Eight.AddHours(2);
    private static readonly DateTime Eleven = Eight.AddHours(3);

    [Fact]
    public void Area_is_unexplored_until_the_player_discovers_or_solves_one_of_its_challenges()
    {
        var exploration = ExplorationOf((QuizOutsideTheArea, Eight));

        var progress = new AreaProgressCalculator().Calculate(
            AreaChallengeIds, exploration, [Solved(QuizOutsideTheArea, Nine)]);

        progress.Should().Be(new AreaProgress(3, 0, 0, AreaProgressStatus.Unexplored, null, null, null));
    }

    [Fact]
    public void Area_is_being_explored_since_the_first_discovery_in_it()
    {
        var exploration = ExplorationOf((Social, Nine), (Quiz, Ten));

        var progress = new AreaProgressCalculator().Calculate(AreaChallengeIds, exploration, [Solved(Quiz, Eleven)]);

        progress.Should().Be(new AreaProgress(3, 2, 1, AreaProgressStatus.Exploring, Nine, null, null));
    }

    [Fact]
    public void Area_is_explored_when_its_last_challenge_is_discovered()
    {
        var exploration = ExplorationOf((Quiz, Eight), (Social, Nine), (Hunt, Ten));

        var progress = new AreaProgressCalculator().Calculate(AreaChallengeIds, exploration, []);

        progress.Should().Be(new AreaProgress(3, 3, 0, AreaProgressStatus.Explored, Eight, Ten, null));
    }

    [Fact]
    public void Area_is_conquered_when_its_last_challenge_is_solved()
    {
        var exploration = ExplorationOf((Quiz, Eight), (Social, Eight), (Hunt, Eight));

        var progress = new AreaProgressCalculator().Calculate(
            AreaChallengeIds, exploration, [Solved(Quiz, Nine), Solved(Hunt, Eleven), Solved(Social, Ten)]);

        progress.Should().Be(new AreaProgress(3, 3, 3, AreaProgressStatus.Conquered, Eight, Eight, Eleven));
    }

    [Fact]
    public void Challenges_solved_by_other_players_do_not_count()
    {
        var exploration = ExplorationOf((Quiz, Eight));
        var otherPlayersCompletion = new ChallengeCompletion(Guid.NewGuid(), Social.Id, Social.Type, Nine, 10);

        var progress = new AreaProgressCalculator().Calculate(AreaChallengeIds, exploration, [otherPlayersCompletion]);

        progress.SolvedCount.Should().Be(0);
    }

    private static PlayerExploration ExplorationOf(params (ExplorableChallenge Challenge, DateTime At)[] discoveries)
    {
        var exploration = new PlayerExploration(PlayerId);
        foreach (var (challenge, at) in discoveries)
        {
            exploration.Discover(challenge.Location, [challenge], at);
        }
        return exploration;
    }

    private static ChallengeCompletion Solved(ExplorableChallenge challenge, DateTime at)
    {
        return new ChallengeCompletion(PlayerId, challenge.Id, challenge.Type, at, 10);
    }
}
