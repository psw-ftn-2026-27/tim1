using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Notifications.Contracts;
using Notifications.Infrastructure.Cleanup;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration;

/// <summary>
/// The tests register their own handler for Follow notifications instead of the modules' real
/// ones; like the database, its log is reset before every test. The daily cleanup does not run
/// here, because it would delete seeded notifications while a test reads them.
/// </summary>
public sealed class NotificationsApiFactory : ExplorerApiFactory
{
    public HandledActionLog HandledActions => Services.GetRequiredService<HandledActionLog>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<HandledActionLog>();
            // The handlers that real modules register (Social's for Follow) are replaced, so these
            // tests check Notifications alone and do not depend on another module's data.
            services.RemoveAll<INotificationActionHandler>();
            services.AddScoped<INotificationActionHandler, TestFollowActionHandler>();
            services.Remove(services.Single(service =>
                service.ServiceType == typeof(IHostedService)
                && service.ImplementationType == typeof(LongReadNotificationsCleanup)));
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<NotificationsApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly NotificationsApiFactory Factory;

    protected BaseIntegrationTest(NotificationsApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<NotificationsDbContext>(NotificationsSeed.All);
        Factory.HandledActions.Actions.Clear();
    }
}
