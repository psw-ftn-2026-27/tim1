using FluentAssertions;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class GastroRankingCalculatorTests
{
    private static readonly DateTime StartsAt = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EndsAt = StartsAt.AddDays(7);
    private static readonly Dictionary<Guid, int> NoComparisons = [];

    private readonly GastroRankingCalculator _calculator = new();
    private readonly GastroChallenge _challenge = ChallengeWithFourEntries();

    private Guid A => _challenge.Entries[0].Id;
    private Guid B => _challenge.Entries[1].Id;
    private Guid C => _challenge.Entries[2].Id;
    private Guid D => _challenge.Entries[3].Id;

    [Fact]
    public void Unfinished_comparison_changes_no_wins_losses_or_explorers()
    {
        TastingLog[] logs = [.. Choices(1, A, B), LogWithPendingComparison(A, B)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        EntryOf(ranking, A).Should().Be(new RankedEntry(
            A, Place: 1, WinPercentage: 100, Wins: 1, Losses: 0, ExplorerCount: 1, IsWinner: false));
        EntryOf(ranking, B).Should().Be(new RankedEntry(
            B, Place: 2, WinPercentage: 0, Wins: 0, Losses: 1, ExplorerCount: 1, IsWinner: false));
    }

    [Fact]
    public void Entry_with_5_explorers_is_ahead_of_one_with_4_that_has_won_every_comparison()
    {
        TastingLog[] logs = [.. Choices(1, A, B), .. Choices(4, B, A), .. Choices(4, C, D)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        ranking.Entries.Select(entry => entry.EntryId).Should().Equal(B, A, C, D);
    }

    [Fact]
    public void Several_comparisons_by_the_same_explorer_count_as_one_explorer()
    {
        var log = LogWithPendingComparison(A, B);
        log.ChooseBetterDish(A, StartsAt.AddHours(2));
        log.RecordTasting(C, new Dictionary<Guid, int> { [B] = 1 }, StartsAt.AddHours(3));
        log.ChooseBetterDish(A, StartsAt.AddHours(3));

        var ranking = _calculator.Rank(_challenge, [log], EndsAt);

        EntryOf(ranking, A).Wins.Should().Be(2);
        EntryOf(ranking, A).ExplorerCount.Should().Be(1);
    }

    [Fact]
    public void Entry_without_a_comparison_is_last_and_has_no_place_or_percentage()
    {
        TastingLog[] logs = [.. Choices(1, B, C), .. Choices(1, D, C)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        ranking.Entries[^1].Should().Be(new RankedEntry(
            A, Place: null, WinPercentage: null, Wins: 0, Losses: 0, ExplorerCount: 0, IsWinner: false));
    }

    // 5 of 7 is 71.43% and 12 of 17 is 70.59%, so both round to 71%, and B has more explorers.
    [Fact]
    public void Entry_with_the_higher_percentage_is_ahead_even_when_the_rounded_percentages_are_equal()
    {
        TastingLog[] logs = [.. Choices(5, A, C), .. Choices(2, C, A), .. Choices(12, B, D), .. Choices(5, D, B)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        EntryOf(ranking, A).Place.Should().Be(1);
        EntryOf(ranking, B).Place.Should().Be(2);
    }

    [Fact]
    public void Among_entries_with_the_same_percentage_the_one_with_more_explorers_is_ahead()
    {
        TastingLog[] logs = [.. Choices(5, A, C), .. Choices(6, B, D)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        EntryOf(ranking, B).Place.Should().Be(1);
        EntryOf(ranking, A).Place.Should().Be(2);
    }

    [Fact]
    public void Entries_equal_in_percentage_and_explorers_share_a_place_and_the_next_place_is_skipped()
    {
        TastingLog[] logs = [.. Choices(5, A, C), .. Choices(5, B, C)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        EntryOf(ranking, A).Place.Should().Be(1);
        EntryOf(ranking, B).Place.Should().Be(1);
        EntryOf(ranking, C).Place.Should().Be(3);
    }

    [Fact]
    public void There_is_no_winner_while_the_challenge_is_ongoing()
    {
        var logs = Choices(5, A, B);

        var ranking = _calculator.Rank(_challenge, logs, EndsAt.AddTicks(-1));

        ranking.Entries.Should().NotContain(entry => entry.IsWinner);
        ranking.NoWinnerReason.Should().Be(NoWinnerReason.Ongoing);
    }

    [Fact]
    public void There_is_a_winner_from_the_moment_the_challenge_ends()
    {
        var logs = Choices(5, A, B);

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        ranking.Entries.Should().ContainSingle(entry => entry.IsWinner).Which.EntryId.Should().Be(A);
        ranking.NoWinnerReason.Should().BeNull();
    }

    [Fact]
    public void All_entries_that_share_the_first_place_are_winners()
    {
        TastingLog[] logs = [.. Choices(5, A, C), .. Choices(5, B, C)];

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        ranking.Entries.Where(entry => entry.IsWinner).Select(entry => entry.EntryId).Should().BeEquivalentTo([A, B]);
    }

    [Fact]
    public void There_is_no_winner_when_no_entry_has_5_explorers()
    {
        var logs = Choices(4, A, B);

        var ranking = _calculator.Rank(_challenge, logs, EndsAt);

        ranking.Entries.Should().NotContain(entry => entry.IsWinner);
        ranking.NoWinnerReason.Should().Be(NoWinnerReason.NotEnoughExplorers);
    }

    [Theory]
    [InlineData(0, 1, 4, 1)]
    [InlineData(1, 0, 1, 4)]
    public void Duel_has_the_same_result_from_both_sides(int entry, int opponent, int wins, int losses)
    {
        TastingLog[] logs = [.. Choices(4, A, B), .. Choices(1, B, A)];

        var duels = _calculator.GetDuels(_challenge.Entries[entry].Id, logs);

        duels.Should().Equal(new DuelResult(_challenge.Entries[opponent].Id, wins, losses));
    }

    private static RankedEntry EntryOf(GastroRanking ranking, Guid entryId)
    {
        return ranking.Entries.Single(entry => entry.EntryId == entryId);
    }

    // Every choice is made by a different explorer.
    private static TastingLog[] Choices(int count, Guid winner, Guid loser)
    {
        return Enumerable.Range(0, count).Select(_ => LogWithChoice(winner, loser)).ToArray();
    }

    private static TastingLog LogWithChoice(Guid winner, Guid loser)
    {
        var log = LogWithPendingComparison(winner, loser);
        log.ChooseBetterDish(winner, StartsAt.AddHours(2));
        return log;
    }

    private static TastingLog LogWithPendingComparison(Guid first, Guid second)
    {
        var log = new TastingLog(Guid.NewGuid(), Guid.NewGuid());
        log.RecordTasting(first, NoComparisons, StartsAt.AddHours(1));
        log.RecordTasting(second, NoComparisons, StartsAt.AddHours(2));
        return log;
    }

    private static GastroChallenge ChallengeWithFourEntries()
    {
        var center = new Location(45.2551, 19.8451);
        var challenge = new GastroChallenge("Najbolji burek", "Burek", "Novi Sad",
            new ChallengeArea(center, 3000), new ChallengePeriod(StartsAt, EndsAt));
        for (var i = 0; i < 4; i++)
        {
            challenge.Enter(Guid.NewGuid(), Guid.NewGuid(), center,
                new DishOffer("Burek", "Sa sirom", 200), Guid.NewGuid(), StartsAt);
        }

        return challenge;
    }
}
