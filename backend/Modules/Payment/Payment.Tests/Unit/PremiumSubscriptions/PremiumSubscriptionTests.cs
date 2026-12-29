using FluentAssertions;
using Payment.Domain.PremiumSubscriptions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PremiumSubscriptions;

public class PremiumSubscriptionTests
{
    private static readonly DateTime TrialStart = new(2026, 3, 15, 10, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime TrialEnd = new(2026, 4, 15, 10, 30, 0, DateTimeKind.Utc);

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

    private static PremiumSubscription SubscriptionWithTrial()
    {
        var subscription = new PremiumSubscription(Guid.NewGuid());
        subscription.StartTrial(TrialStart);
        return subscription;
    }
}
