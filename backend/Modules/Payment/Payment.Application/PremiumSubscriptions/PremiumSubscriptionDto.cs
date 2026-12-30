namespace Payment.Application.PremiumSubscriptions;

/// <summary>
/// The subscription panel of a venue owner. <c>ExpiresAt</c> is the end of the trial, or of the
/// paid period when <c>IsPaid</c>; it stays filled after premium expires.
/// </summary>
public sealed record PremiumSubscriptionDto(
    bool IsPremium,
    DateTime? TrialEndsAt,
    bool CanStartTrial,
    decimal MonthlyPrice,
    DateTime? ExpiresAt,
    bool IsPaid,
    bool IsExpiringSoon,
    decimal AvailableBalance);
