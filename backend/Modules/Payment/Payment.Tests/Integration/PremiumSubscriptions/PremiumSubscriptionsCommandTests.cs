using System.Net;
using FluentAssertions;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PremiumSubscriptions;

public class PremiumSubscriptionsCommandTests : BaseIntegrationTest
{
    public PremiumSubscriptionsCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venue_owner_starts_a_trial_and_their_only_subscription_ends_in_a_month()
    {
        var owner = PremiumSubscriptionSeed.OwnerWithoutSubscription;
        var client = Factory.CreateClientFor(owner, "venue");

        var response = await client.PostAsync("/api/payment/premium-subscription/trial", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedSubscription = assertContext.PremiumSubscriptions.Single(subscription =>
            subscription.OwnerId == owner);
        storedSubscription.TrialEndsAt.Should().BeCloseTo(DateTime.UtcNow.AddMonths(1), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Venue_owner_cannot_start_a_second_trial()
    {
        var owner = PremiumSubscriptionSeed.ActiveTrial.OwnerId;
        var client = Factory.CreateClientFor(owner, "venue");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var trialEndBefore = arrangeContext.PremiumSubscriptions
            .Single(subscription => subscription.OwnerId == owner).TrialEndsAt;

        var response = await client.PostAsync("/api/payment/premium-subscription/trial", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedSubscription = assertContext.PremiumSubscriptions.Single(subscription =>
            subscription.OwnerId == owner);
        storedSubscription.Id.Should().Be(PremiumSubscriptionSeed.ActiveTrial.Id);
        storedSubscription.TrialEndsAt.Should().Be(trialEndBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_trial()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/payment/premium-subscription/trial", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tourist_cannot_start_a_trial()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/payment/premium-subscription/trial", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Month_paid_during_the_trial_is_added_to_its_end_and_taken_from_the_wallet()
    {
        var owner = PremiumSubscriptionSeed.ActiveTrial.OwnerId;
        var client = Factory.CreateClientFor(owner, "venue");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var trialEndBefore = arrangeContext.PremiumSubscriptions
            .Single(subscription => subscription.OwnerId == owner).TrialEndsAt!.Value;
        var transactionCountBefore = arrangeContext.Wallets
            .Single(wallet => wallet.OwnerId == owner).Transactions.Count;
        var expectedAvailableBalance = WalletSeed.TrialOwnersWallet.AvailableBalance - 30m;

        var response = await client.PostAsync("/api/payment/premium-subscription/paid-months", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedSubscription = assertContext.PremiumSubscriptions.Single(subscription =>
            subscription.OwnerId == owner);
        storedSubscription.PaidUntil.Should().Be(trialEndBefore.AddMonths(1));
        storedSubscription.TrialEndsAt.Should().Be(trialEndBefore);
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.OwnerId == owner);
        storedWallet.AvailableBalance.Should().Be(expectedAvailableBalance);
        storedWallet.Transactions.Should().HaveCount(transactionCountBefore + 1);
        storedWallet.Transactions.Should().ContainSingle(transaction =>
            transaction.Type == TransactionType.SubscriptionPayment
            && transaction.Amount == 30m
            && transaction.BalanceAfter == expectedAvailableBalance);
    }

    [Fact]
    public async Task Venue_owner_without_a_subscription_pays_the_first_month_and_gets_one()
    {
        var owner = WalletSeed.NewSubscribersWallet.OwnerId;
        var client = Factory.CreateClientFor(owner, "venue");

        var response = await client.PostAsync("/api/payment/premium-subscription/paid-months", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedSubscription = assertContext.PremiumSubscriptions.Single(subscription =>
            subscription.OwnerId == owner);
        storedSubscription.PaidUntil.Should().BeCloseTo(DateTime.UtcNow.AddMonths(1), TimeSpan.FromMinutes(1));
        storedSubscription.TrialEndsAt.Should().BeNull();
    }

    [Fact]
    public async Task Venue_owner_without_enough_money_cannot_pay_for_a_month()
    {
        var owner = WalletSeed.WalletBelowMonthlyPrice.OwnerId;
        var client = Factory.CreateClientFor(owner, "venue");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var transactionCountBefore = arrangeContext.Wallets
            .Single(wallet => wallet.OwnerId == owner).Transactions.Count;

        var response = await client.PostAsync("/api/payment/premium-subscription/paid-months", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.PremiumSubscriptions.Any(subscription => subscription.OwnerId == owner).Should().BeFalse();
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.OwnerId == owner);
        storedWallet.AvailableBalance.Should().Be(WalletSeed.WalletBelowMonthlyPrice.AvailableBalance);
        storedWallet.Transactions.Should().HaveCount(transactionCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_pay_for_a_month()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/payment/premium-subscription/paid-months", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tourist_cannot_pay_for_a_month()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/payment/premium-subscription/paid-months", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
