using FluentAssertions;
using Payment.Domain.PremiumSubscriptions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PremiumSubscriptions;

public class PremiumSubscriptionTests
{
    private static readonly DateTime TrialStart = new(2026, 3, 15, 10, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime TrialEnd = new(2026, 4, 15, 10, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime PaymentTime = new(2026, 6, 20, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PaidEnd = new(2026, 7, 20, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Trial_ends_exactly_one_calendar_month_after_it_starts()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());

        subscription.StartTrial(TrialStart);

        subscription.TrialEndsAt.Should().Be(TrialEnd);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    public void Used_trial_cannot_start_again_while_it_runs_or_after_it_expires(int daysAfterStart)
    {
        var subscription = SubscriptionWithTrial();

        var starting = () => subscription.StartTrial(TrialStart.AddDays(daysAfterStart));

        starting.Should().Throw<DomainException>();
        subscription.TrialEndsAt.Should().Be(TrialEnd);
    }

    [Fact]
    public void Owner_who_has_not_started_a_trial_is_not_premium()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());

        var isPremium = subscription.IsPremiumAt(TrialStart);

        isPremium.Should().BeFalse();
    }

    [Theory]
    [InlineData(-TimeSpan.TicksPerDay, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Owner_is_premium_up_to_and_including_the_moment_the_trial_ends(long ticksFromEnd, bool expected)
    {
        var subscription = SubscriptionWithTrial();

        var isPremium = subscription.IsPremiumAt(TrialEnd.AddTicks(ticksFromEnd));

        isPremium.Should().Be(expected);
    }

    [Fact]
    public void Month_paid_during_the_trial_is_added_to_the_end_of_the_trial()
    {
        var subscription = SubscriptionWithTrial();

        subscription.AddPaidMonth(TrialStart.AddDays(10));

        subscription.PaidUntil.Should().Be(TrialEnd.AddMonths(1));
        subscription.TrialEndsAt.Should().Be(TrialEnd);
    }

    [Fact]
    public void Month_paid_during_the_paid_period_is_added_to_the_end_of_that_period()
    {
        var subscription = SubscriptionWithPaidMonth();

        subscription.AddPaidMonth(PaymentTime.AddDays(10));

        subscription.PaidUntil.Should().Be(PaidEnd.AddMonths(1));
    }

    [Fact]
    public void First_month_without_a_trial_starts_at_the_moment_of_payment()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());

        subscription.AddPaidMonth(PaymentTime);

        subscription.PaidUntil.Should().Be(PaidEnd);
    }

    [Fact]
    public void Month_paid_after_the_trial_expired_starts_at_the_moment_of_payment()
    {
        var subscription = SubscriptionWithTrial();
        var paymentTime = TrialEnd.AddDays(5);

        subscription.AddPaidMonth(paymentTime);

        subscription.PaidUntil.Should().Be(paymentTime.AddMonths(1));
    }

    [Fact]
    public void Month_paid_after_the_paid_period_expired_starts_at_the_moment_of_payment()
    {
        var subscription = SubscriptionWithPaidMonth();
        var paymentTime = PaidEnd.AddDays(5);

        subscription.AddPaidMonth(paymentTime);

        subscription.PaidUntil.Should().Be(paymentTime.AddMonths(1));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    public void Owner_who_paid_for_a_month_cannot_start_a_trial_even_after_it_expires(int daysAfterPayment)
    {
        var subscription = SubscriptionWithPaidMonth();

        var starting = () => subscription.StartTrial(PaymentTime.AddDays(daysAfterPayment));

        starting.Should().Throw<DomainException>();
        subscription.CanStartTrial().Should().BeFalse();
        subscription.TrialEndsAt.Should().BeNull();
    }

    [Theory]
    [InlineData(-TimeSpan.TicksPerDay, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Owner_is_premium_up_to_and_including_the_moment_the_paid_period_ends(long ticksFromEnd, bool expected)
    {
        var subscription = SubscriptionWithPaidMonth();

        var isPremium = subscription.IsPremiumAt(PaidEnd.AddTicks(ticksFromEnd));

        isPremium.Should().Be(expected);
    }

    [Theory]
    [InlineData(-7 * TimeSpan.TicksPerDay - 1, false)]
    [InlineData(-7 * TimeSpan.TicksPerDay, true)]
    [InlineData(1, false)]
    public void Premium_expires_soon_only_in_its_last_seven_days(long ticksFromEnd, bool expected)
    {
        var subscription = SubscriptionWithPaidMonth();

        var isExpiringSoon = subscription.IsExpiringSoonAt(PaidEnd.AddTicks(ticksFromEnd));

        isExpiringSoon.Should().Be(expected);
    }

    [Fact]
    public void Premium_that_never_began_does_not_expire_soon()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());

        var isExpiringSoon = subscription.IsExpiringSoonAt(PaymentTime);

        isExpiringSoon.Should().BeFalse();
    }

    private static PremiumSubscription SubscriptionWithPaidMonth()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());
        subscription.AddPaidMonth(PaymentTime);
        return subscription;
    }

    private static PremiumSubscription SubscriptionWithTrial()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());
        subscription.StartTrial(TrialStart);
        return subscription;
    }
}
