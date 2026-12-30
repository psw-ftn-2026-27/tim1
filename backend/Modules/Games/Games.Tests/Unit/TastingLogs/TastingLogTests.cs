using FluentAssertions;
using Games.Domain.TastingLogs;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TastingLogs;

public sealed class TastingLogTests
{
    private static readonly DateTime FirstTastedAt = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SecondTastedAt = FirstTastedAt.AddHours(1);
    private static readonly DateTime ThirdTastedAt = FirstTastedAt.AddHours(2);
    private static readonly Guid FirstEntry = Guid.NewGuid();
    private static readonly Guid SecondEntry = Guid.NewGuid();
    private static readonly Guid ThirdEntry = Guid.NewGuid();
    private static readonly Dictionary<Guid, int> NoComparisons = [];

    [Fact]
    public void First_tasting_leads_to_no_comparison()
    {
        var log = new TastingLog(Guid.NewGuid(), Guid.NewGuid());

        log.RecordTasting(FirstEntry, NoComparisons, FirstTastedAt);

        log.Tastings.Should().ContainSingle(tasting =>
            tasting.EntryId == FirstEntry && tasting.TastedAt == FirstTastedAt);
        log.Comparisons.Should().BeEmpty();
    }

    [Fact]
    public void Second_tasting_leads_to_one_comparison_of_the_two_dishes()
    {
        var log = LogWithOneTasting();

        log.RecordTasting(SecondEntry, NoComparisons, SecondTastedAt);

        var comparison = log.Comparisons.Should().ContainSingle().Subject;
        ComparedEntries(comparison).Should().BeEquivalentTo([FirstEntry, SecondEntry]);
        comparison.IsFinished.Should().BeFalse();
    }

    [Fact]
    public void Third_tasting_leads_to_only_one_new_comparison()
    {
        var log = LogWithFinishedComparison();

        log.RecordTasting(ThirdEntry, NoComparisons, ThirdTastedAt);

        log.Comparisons.Should().HaveCount(2);
        log.Comparisons.Should().ContainSingle(comparison => !comparison.IsFinished);
    }

    [Fact]
    public void Same_entry_cannot_be_tasted_twice()
    {
        var log = LogWithOneTasting();

        var secondTasting = () => log.RecordTasting(FirstEntry, NoComparisons, SecondTastedAt);

        secondTasting.Should().Throw<DomainException>();
        log.Tastings.Should().ContainSingle();
    }

    [Fact]
    public void Next_tasting_is_possible_after_exactly_30_minutes()
    {
        var log = LogWithOneTasting();

        log.RecordTasting(SecondEntry, NoComparisons, FirstTastedAt.AddMinutes(30));

        log.Tastings.Should().HaveCount(2);
    }

    [Fact]
    public void Next_tasting_is_not_possible_just_before_30_minutes_have_passed()
    {
        var log = LogWithOneTasting();

        var tooEarly = () => log.RecordTasting(
            SecondEntry, NoComparisons, FirstTastedAt.AddMinutes(30).AddTicks(-1));

        tooEarly.Should().Throw<DomainException>();
        log.Tastings.Should().ContainSingle();
    }

    [Fact]
    public void New_dish_is_compared_with_the_tasted_one_that_has_the_fewest_comparisons()
    {
        var log = LogWithFinishedComparison();
        var counts = new Dictionary<Guid, int> { [FirstEntry] = 3, [SecondEntry] = 2 };

        log.RecordTasting(ThirdEntry, counts, ThirdTastedAt);

        ComparedEntries(log.PendingComparison!).Should().BeEquivalentTo([SecondEntry, ThirdEntry]);
    }

    [Fact]
    public void Among_dishes_with_equally_many_comparisons_the_one_tasted_earlier_is_compared()
    {
        var log = LogWithFinishedComparison();
        var counts = new Dictionary<Guid, int> { [FirstEntry] = 2, [SecondEntry] = 2 };

        log.RecordTasting(ThirdEntry, counts, ThirdTastedAt);

        ComparedEntries(log.PendingComparison!).Should().BeEquivalentTo([FirstEntry, ThirdEntry]);
    }

    [Fact]
    public void New_tasting_is_not_possible_while_a_comparison_waits()
    {
        var log = LogWithPendingComparison();

        var tasting = () => log.RecordTasting(ThirdEntry, NoComparisons, ThirdTastedAt);

        tasting.Should().Throw<DomainException>();
        log.Tastings.Should().HaveCount(2);
    }

    [Fact]
    public void Dish_that_is_not_compared_cannot_be_chosen()
    {
        var log = LogWithPendingComparison();

        var choice = () => log.ChooseBetterDish(ThirdEntry, ThirdTastedAt);

        choice.Should().Throw<DomainException>();
        log.Comparisons.Single().IsFinished.Should().BeFalse();
    }

    [Fact]
    public void Choice_cannot_be_changed()
    {
        var log = LogWithFinishedComparison();

        var secondChoice = () => log.ChooseBetterDish(SecondEntry, ThirdTastedAt);

        secondChoice.Should().Throw<DomainException>();
        log.Comparisons.Single().WinnerEntryId.Should().Be(FirstEntry);
    }

    private static TastingLog LogWithFinishedComparison()
    {
        var log = LogWithPendingComparison();
        log.ChooseBetterDish(FirstEntry, SecondTastedAt);
        return log;
    }

    private static TastingLog LogWithPendingComparison()
    {
        var log = LogWithOneTasting();
        log.RecordTasting(SecondEntry, NoComparisons, SecondTastedAt);
        return log;
    }

    private static TastingLog LogWithOneTasting()
    {
        var log = new TastingLog(Guid.NewGuid(), Guid.NewGuid());
        log.RecordTasting(FirstEntry, NoComparisons, FirstTastedAt);
        return log;
    }

    private static Guid[] ComparedEntries(Comparison comparison) => [comparison.FirstEntryId, comparison.SecondEntryId];
}
