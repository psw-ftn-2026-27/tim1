using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Payment.Domain.ScratchRewards;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration;

/// <summary>Today is the scratch day of the integration tests, so they pass on every day of the week.</summary>
public sealed class PaymentApiFactory : ExplorerApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        var today = new ScratchCalendar(DayOfWeek.Monday).DateOf(DateTime.UtcNow);
        builder.UseSetting("Payment:ScratchDay", today.DayOfWeek.ToString());
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<PaymentApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly PaymentApiFactory Factory;

    protected BaseIntegrationTest(PaymentApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<PaymentDbContext>(PaymentSeed.All);
    }
}
