using System.Net;
using FluentAssertions;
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
}
