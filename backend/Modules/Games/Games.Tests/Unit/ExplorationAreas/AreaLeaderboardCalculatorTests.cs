using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.ExplorationAreas;
using Xunit;

namespace Games.Tests.Unit.ExplorationAreas;

public sealed class AreaLeaderboardCalculatorTests
{
    private static readonly Guid Quiz = Guid.NewGuid();
    private static readonly Guid Social = Guid.NewGuid();
    private static readonly Guid Hunt = Guid.NewGuid();
    private static readonly Guid QuizOutsideTheArea = Guid.NewGuid();
    private static readonly Guid[] AreaChallengeIds = [Quiz, Social, Hunt];
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bojan = Guid.NewGuid();
    private static readonly Guid Ceca = Guid.NewGuid();
    private static readonly DateTime Eight = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Nine = Eight.AddHours(1);
    private static readonly DateTime Ten = Eight.AddHours(2);
    private static readonly DateTime Eleven = Eight.AddHours(3);

    [Fact]
    public void Player_who_solved_more_challenges_of_the_area_ranks_higher()
    {
        ChallengeCompletion[] completions =
        [
            Solved(Ana, Quiz, Eight),
            Solved(Bojan, Quiz, Nine), Solved(Bojan, Social, Ten),
            Solved(Ana, QuizOutsideTheArea, Eleven)
        ];

        var entries = new AreaLeaderboardCalculator().Rank(AreaChallengeIds, completions, null);

        entries.Select(entry => (entry.Rank, entry.PlayerId, entry.SolvedCount))
            .Should().Equal((1, Bojan, 2), (2, Ana, 1));
    }

    [Fact]
    public void With_an_equal_count_the_player_who_reached_it_earlier_ranks_higher()
    {
        ChallengeCompletion[] completions =
        [
            Solved(Ana, Quiz, Eight), Solved(Ana, Social, Eleven),
            Solved(Bojan, Hunt, Nine), Solved(Bojan, Quiz, Ten)
        ];

        var entries = new AreaLeaderboardCalculator().Rank(AreaChallengeIds, completions, null);

        entries.Select(entry => (entry.PlayerId, entry.ReachedAt)).Should().Equal((Bojan, Ten), (Ana, Eleven));
    }

    [Fact]
    public void First_player_to_solve_every_challenge_is_the_conqueror()
    {
        ChallengeCompletion[] completions =
        [
            Solved(Ana, Quiz, Eight), Solved(Ana, Social, Nine), Solved(Ana, Hunt, Eleven),
            Solved(Bojan, Quiz, Eight), Solved(Bojan, Social, Eight), Solved(Bojan, Hunt, Ten),
            Solved(Ceca, Quiz, Eight)
        ];

        var entries = new AreaLeaderboardCalculator().Rank(AreaChallengeIds, completions, null);

        entries.Where(entry => entry.IsConqueror).Should().ContainSingle().Which.PlayerId.Should().Be(Bojan);
    }

    [Fact]
    public void Area_has_no_conqueror_until_someone_solves_every_challenge()
    {
        ChallengeCompletion[] completions = [Solved(Ana, Quiz, Eight), Solved(Ana, Social, Nine)];

        var entries = new AreaLeaderboardCalculator().Rank(AreaChallengeIds, completions, null);

        entries.Should().NotContain(entry => entry.IsConqueror);
    }

    [Fact]
    public void Archived_area_counts_only_challenges_solved_before_it_was_archived()
    {
        ChallengeCompletion[] completions =
        [
            Solved(Ana, Quiz, Eight), Solved(Ana, Social, Eleven),
            Solved(Bojan, Hunt, Nine), Solved(Bojan, Quiz, Nine),
            Solved(Ceca, Quiz, Eleven)
        ];

        var entries = new AreaLeaderboardCalculator().Rank(AreaChallengeIds, completions, archivedAt: Ten);

        entries.Select(entry => (entry.PlayerId, entry.SolvedCount)).Should().Equal((Bojan, 2), (Ana, 1));
    }

    private static ChallengeCompletion Solved(Guid playerId, Guid challengeId, DateTime at)
    {
        return new ChallengeCompletion(playerId, challengeId, ChallengeType.Quiz, at, 10);
    }
}
