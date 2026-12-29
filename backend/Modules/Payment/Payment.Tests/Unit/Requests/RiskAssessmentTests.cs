using FluentAssertions;
using Payment.Domain.Requests;
using Xunit;

namespace Payment.Tests.Unit.Requests;

public class RiskAssessmentTests
{
    private static RiskSignal Calculated(RiskSignalKind kind, decimal contribution) =>
        new(kind, contribution, contribution, null);

    private static RiskSignal Skipped(RiskSignalKind kind) =>
        new(kind, null, null, SkipReason.NoResolvedRequests);

    [Fact]
    public void Risk_is_unknown_when_all_signals_are_skipped()
    {
        var assessment = new RiskAssessment(
            [Skipped(RiskSignalKind.PendingAmount), Skipped(RiskSignalKind.RejectedRequests)]);

        assessment.Level.Should().Be(RiskLevel.Unknown);
    }

    [Fact]
    public void Skipped_signal_does_not_count_in_the_average_of_the_score()
    {
        var assessment = new RiskAssessment(
        [
            Calculated(RiskSignalKind.PendingAmount, 0.4m),
            Calculated(RiskSignalKind.RejectedRequests, 0.2m),
            Skipped(RiskSignalKind.UnspentTopUps)
        ]);

        assessment.Score.Should().Be(0.3m);
    }

    [Fact]
    public void Signal_at_its_maximum_gives_at_least_medium_risk()
    {
        var assessment = new RiskAssessment(
        [
            Calculated(RiskSignalKind.PendingAmount, 1m),
            Calculated(RiskSignalKind.RejectedRequests, 0m),
            Calculated(RiskSignalKind.TimeSinceFirstTransaction, 0m),
            Calculated(RiskSignalKind.WithdrawalsAgainstTopUps, 0m)
        ]);

        assessment.Level.Should().BeOneOf(RiskLevel.Medium, RiskLevel.High);
    }

    [Theory]
    [InlineData(0.3, RiskLevel.Medium)]
    [InlineData(0.6, RiskLevel.High)]
    public void Score_on_the_boundary_of_a_level_belongs_to_the_higher_level(double score, RiskLevel expectedLevel)
    {
        var assessment = new RiskAssessment([Calculated(RiskSignalKind.PendingAmount, (decimal)score)]);

        assessment.Level.Should().Be(expectedLevel);
    }

    [Fact]
    public void Similarity_is_one_minus_the_average_difference_of_the_contributions_of_common_signals()
    {
        var current = new RiskAssessment(
        [
            Calculated(RiskSignalKind.PendingAmount, 0.8m),
            Calculated(RiskSignalKind.RejectedRequests, 0.2m),
            Calculated(RiskSignalKind.TimeSinceFirstTransaction, 0.5m)
        ]);
        var stored = new RiskAssessment(
        [
            Calculated(RiskSignalKind.PendingAmount, 0.6m),
            Calculated(RiskSignalKind.RejectedRequests, 0.3m),
            Calculated(RiskSignalKind.TimeSinceFirstTransaction, 0.5m)
        ]);

        var similarity = current.SimilarityTo(stored);

        similarity.Should().Be(0.9m);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void Assessments_are_comparable_only_with_at_least_three_common_signals(int commonSignals, bool comparable)
    {
        RiskSignalKind[] kinds =
        [
            RiskSignalKind.PendingAmount, RiskSignalKind.TimeSinceFirstTransaction,
            RiskSignalKind.WithdrawalsAgainstTopUps
        ];
        var current = new RiskAssessment(kinds.Select(kind => Calculated(kind, 0.5m)));
        var stored = new RiskAssessment(
            kinds.Select((kind, index) => index < commonSignals ? Calculated(kind, 0.5m) : Skipped(kind)));

        var similarity = current.SimilarityTo(stored);

        (similarity is not null).Should().Be(comparable);
    }

    [Fact]
    public void Signal_skipped_by_one_assessment_does_not_count_in_the_similarity()
    {
        var current = new RiskAssessment(
        [
            Calculated(RiskSignalKind.PendingAmount, 0.5m),
            Calculated(RiskSignalKind.TimeSinceFirstTransaction, 0.5m),
            Calculated(RiskSignalKind.WithdrawalsAgainstTopUps, 0.5m),
            Calculated(RiskSignalKind.RejectedRequests, 1m)
        ]);
        var stored = new RiskAssessment(
        [
            Calculated(RiskSignalKind.PendingAmount, 0.5m),
            Calculated(RiskSignalKind.TimeSinceFirstTransaction, 0.5m),
            Calculated(RiskSignalKind.WithdrawalsAgainstTopUps, 0.5m),
            Skipped(RiskSignalKind.RejectedRequests)
        ]);

        var similarity = current.SimilarityTo(stored);

        similarity.Should().Be(1m);
    }
}
