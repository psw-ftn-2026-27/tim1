using Payment.Domain.TopUpRequests;
using Payment.Domain.WithdrawalRequests;

namespace Payment.Domain.Requests;

/// <summary>
/// Picks, from resolved requests of one kind already loaded by the caller, those whose stored
/// assessment is most like the current assessment of the request under review. It changes and
/// loads nothing. What is shown is decided here only: the threshold and the maximum below are
/// starting assumptions and are expected to change.
/// </summary>
public sealed class SimilarRequestFinder
{
    private const decimal MinimumSimilarity = 0.7m;
    private const int MaximumCount = 5;

    public IReadOnlyList<SimilarRequest> FindSimilarTopUps(RiskAssessment current, IEnumerable<TopUpRequest> resolved)
    {
        return Find(current, resolved.Select(request => (request.Id, request.Decision)));
    }

    public IReadOnlyList<SimilarRequest> FindSimilarWithdrawals(RiskAssessment current, IEnumerable<WithdrawalRequest> resolved)
    {
        return Find(current, resolved.Select(request => (request.Id, request.Decision)));
    }

    // Only decisions of an administrator with a record count; the most alike first, and the
    // newer decision first when they are equally alike.
    private static IReadOnlyList<SimilarRequest> Find(
        RiskAssessment current,
        IEnumerable<(Guid Id, RequestDecision? Decision)> resolved)
    {
        return [.. resolved
            .Where(request => request.Decision is { DecidedBy: DecisionMaker.Administrator })
            .Select(request => (request.Id, request.Decision!.DecidedAt, Similarity: current.SimilarityTo(request.Decision.Assessment)))
            .Where(request => request.Similarity >= MinimumSimilarity)
            .OrderByDescending(request => request.Similarity)
            .ThenByDescending(request => request.DecidedAt)
            .Take(MaximumCount)
            .Select(request => new SimilarRequest(request.Id, request.Similarity!.Value))];
    }
}
