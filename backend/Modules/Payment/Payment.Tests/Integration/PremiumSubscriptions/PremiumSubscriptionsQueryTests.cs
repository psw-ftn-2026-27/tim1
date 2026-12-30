using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.PremiumSubscriptions;
using Payment.Domain.PremiumSubscriptions;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.PremiumSubscriptions;

public class PremiumSubscriptionsQueryTests : BaseIntegrationTest
{
    public PremiumSubscriptionsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venue_owner_without_a_subscription_sees_a_free_account_the_right_to_a_trial_and_the_price()
    {
        var client = Factory.CreateClientFor(PremiumSubscriptionSeed.OwnerWithoutSubscription, "venue");

        var subscription = await client.GetFromJsonAsync<PremiumSubscriptionDto>(
            "/api/payment/premium-subscription", JsonOptions);

        subscription!.IsPremium.Should().BeFalse();
        subscription.TrialEndsAt.Should().BeNull();
        subscription.CanStartTrial.Should().BeTrue();
        subscription.MonthlyPrice.Should().Be(PremiumSubscription.MonthlyPrice);
    }

    [Fact]
    public async Task Venue_owner_sees_a_premium_account_and_its_end_during_the_trial()
    {
        var client = Factory.CreateClientFor(PremiumSubscriptionSeed.ActiveTrial.OwnerId, "venue");

        var subscription = await client.GetFromJsonAsync<PremiumSubscriptionDto>(
            "/api/payment/premium-subscription", JsonOptions);

        subscription!.IsPremium.Should().BeTrue();
        subscription.TrialEndsAt.Should().BeCloseTo(
            PremiumSubscriptionSeed.ActiveTrial.TrialEndsAt!.Value, TimeSpan.FromMilliseconds(1));
        subscription.CanStartTrial.Should().BeFalse();
    }

    [Fact]
    public async Task Venue_owner_sees_a_free_account_without_a_new_trial_after_the_trial_expires()
    {
        var client = Factory.CreateClientFor(PremiumSubscriptionSeed.ExpiredTrial.OwnerId, "venue");

        var subscription = await client.GetFromJsonAsync<PremiumSubscriptionDto>(
            "/api/payment/premium-subscription", JsonOptions);

        subscription!.IsPremium.Should().BeFalse();
        subscription.CanStartTrial.Should().BeFalse();
    }

    [Fact]
    public async Task Venue_owner_with_a_paid_month_sees_when_it_expires_and_their_available_balance()
    {
        var client = Factory.CreateClientFor(PremiumSubscriptionSeed.PaidMonth.OwnerId, "venue");

        var subscription = await client.GetFromJsonAsync<PremiumSubscriptionDto>(
            "/api/payment/premium-subscription", JsonOptions);

        subscription!.IsPremium.Should().BeTrue();
        subscription.IsPaid.Should().BeTrue();
        subscription.ExpiresAt.Should().BeCloseTo(
            PremiumSubscriptionSeed.PaidMonth.PaidUntil!.Value, TimeSpan.FromMilliseconds(1));
        subscription.AvailableBalance.Should().Be(WalletSeed.PaidMonthOwnersWallet.AvailableBalance);
    }

    [Fact]
    public async Task Venue_owner_without_a_wallet_sees_a_balance_of_zero()
    {
        var client = Factory.CreateClientFor(PremiumSubscriptionSeed.OwnerWithoutSubscription, "venue");

        var subscription = await client.GetFromJsonAsync<PremiumSubscriptionDto>(
            "/api/payment/premium-subscription", JsonOptions);

        subscription!.AvailableBalance.Should().Be(0);
    }
}
