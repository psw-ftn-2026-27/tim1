using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application;
using Notifications.Application.NotificationCleanup;
using Notifications.Application.NotificationInbox;
using Notifications.Application.NotificationPreferences;
using Notifications.Application.Notifications;
using Notifications.Application.NotificationSending;
using Notifications.Contracts;
using Notifications.Infrastructure.Cleanup;
using Notifications.Infrastructure.Persistence;
using Notifications.Infrastructure.Persistence.NotificationPreferences;
using Notifications.Infrastructure.Persistence.Notifications;
using Shared.Infrastructure;

namespace Notifications.Infrastructure;

/// <summary>
/// Registers everything of the module except live delivery: INotificationDelivery is
/// implemented with SignalR in Notifications.Api and registered by AddNotificationsControllers.
/// </summary>
public static class NotificationsModuleExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<NotificationsDbContext>(configuration, "notifications");
        services.AddHostedService<NotificationsModuleInitializer>();
        services.AddHostedService<LongReadNotificationsCleanup>();
        services.AddAutoMapper(mapper => mapper.AddProfile<NotificationsMapperProfile>());

        AddRepositories(services);
        AddUseCases(services);

        services.AddScoped<INotificationsApi, NotificationsApi>();

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<NotificationsDbContext>());
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationReadRepository, NotificationReadRepository>();
        services.AddScoped<INotificationPreferenceRepository, NotificationPreferenceRepository>();
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.AddScoped<NotificationSendingService>();
        services.AddScoped<NotificationInboxService>();
        services.AddScoped<NotificationInboxQueries>();
        services.AddScoped<NotificationPreferencesService>();
        services.AddScoped<NotificationPreferencesQueries>();
        services.AddScoped<NotificationCleanupService>();
    }
}
