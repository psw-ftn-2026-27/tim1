using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Contracts;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.PremiumVerification;

public class PremiumVerificationQueryTests : BaseIntegrationTest
{
    public PremiumVerificationQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venue_owner_with_an_active_trial_is_premium()
    {
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var isPremium = await paymentApi.IsPremiumAsync(PremiumSubscriptionSeed.ActiveTrial.OwnerId);

        isPremium.Should().BeTrue();
    }

    [Fact]
    public async Task Venue_owner_without_a_subscription_is_not_premium()
    {
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var isPremium = await paymentApi.IsPremiumAsync(PremiumSubscriptionSeed.OwnerWithoutSubscription);

        isPremium.Should().BeFalse();
    }
}
