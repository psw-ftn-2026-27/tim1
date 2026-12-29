namespace Payment.Domain.Requests;

/// <summary>Why a signal could not be calculated and was left out of the assessment.</summary>
public enum SkipReason
{
    NoApprovedRequests,
    NoTransactions,
    NoTopUpsAndNoEarnings,
    NoTopUps,
    NoResolvedRequests,
    NotApplicable
}
