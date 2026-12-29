namespace Payment.Application.PremiumSubscriptions;

public sealed record PremiumSubscriptionDto(
    bool IsPremium,
    DateTime? TrialEndsAt,
    bool CanStartTrial,
    decimal MonthlyPrice);
