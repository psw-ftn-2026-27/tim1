using FluentAssertions;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;
using Xunit;

namespace Payment.Tests.Unit.Requests;

public class SimilarRequestFinderTests
{
    private readonly SimilarRequestFinder _finder = new();

    private static readonly RiskAssessment Current = AssessmentWithRejected(0.5m);

    // Every contribution of the current assessment is 0.5; the similarity of one made by this
    // method is one minus a quarter of the difference of the last signal from 0.5.
    private static RiskAssessment AssessmentWithRejected(decimal contribution) => new(
    [
        new RiskSignal(RiskSignalKind.PendingAmount, 0.5m, 0.5m, null),
        new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0.5m, 0.5m, null),
        new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0.5m, 0.5m, null),
        new RiskSignal(RiskSignalKind.RejectedRequests, contribution, contribution, null)
    ]);

    private static TopUpRequest ApprovedByAdministrator(RiskAssessment assessment)
    {
        var request = new TopUpRequest(Guid.NewGuid(), 100m);
        request.Approve(RequestDecision.ByAdministrator(assessment.Level, assessment));
        return request;
    }

    // Three signals differ from the current ones by the same amount and the fourth does not,
    // so the similarity is one minus three quarters of that amount.
    [Theory]
    [InlineData(0.9, true)]
    [InlineData(0.91, false)]
    public void Request_with_exactly_seventy_percent_similarity_is_found_and_one_just_below_is_not(
        double contribution, bool found)
    {
        var differing = (decimal)contribution;
        var stored = ApprovedByAdministrator(new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.PendingAmount, differing, differing, null),
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, differing, differing, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, differing, differing, null),
            new RiskSignal(RiskSignalKind.RejectedRequests, 0.5m, 0.5m, null)
        ]));

        var similar = _finder.FindSimilarTopUps(Current, [stored]);

        similar.Any().Should().Be(found);
    }

    [Fact]
    public void Five_most_similar_are_returned_from_six_similar_ones_starting_with_the_most_similar()
    {
        var requests = new[] { 0.5m, 0.6m, 0.7m, 0.8m, 0.9m, 1.0m }
            .Select(contribution => ApprovedByAdministrator(AssessmentWithRejected(contribution)))
            .ToList();

        var similar = _finder.FindSimilarTopUps(Current, requests);

        similar.Select(item => item.RequestId).Should().Equal(
            requests[0].Id, requests[1].Id, requests[2].Id, requests[3].Id, requests[4].Id);
        similar.Select(item => item.Similarity).Should().BeInDescendingOrder();
    }

    [Fact]
    public void Top_up_approved_by_the_system_is_not_found()
    {
        var lowRisk = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.PendingAmount, 0.1m, 0.1m, null),
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0.1m, 0.1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0.1m, 0.1m, null)
        ]);
        var request = new TopUpRequest(Guid.NewGuid(), 100m);
        request.Approve(RequestDecision.BySystem(lowRisk, DateTime.UtcNow));

        var similar = _finder.FindSimilarTopUps(lowRisk, [request]);

        similar.Should().BeEmpty();
    }

    [Fact]
    public void Newer_decision_comes_first_when_requests_are_equally_similar()
    {
        var older = ApprovedByAdministrator(AssessmentWithRejected(0.5m));
        Thread.Sleep(10);
        var newer = ApprovedByAdministrator(AssessmentWithRejected(0.5m));

        var similar = _finder.FindSimilarTopUps(Current, [older, newer]);

        similar.Select(item => item.RequestId).Should().Equal(newer.Id, older.Id);
    }
}
