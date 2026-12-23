using Microsoft.Extensions.DependencyInjection;
using Notifications.Application.Notifications;

namespace Notifications.Api;

public static class NotificationsApiExtensions
{
    /// <summary>
    /// Besides the controllers, registers live delivery: it is implemented here, beside the hub,
    /// and Infrastructure cannot reference Api. Host.Api calls AddSignalR and maps the hub.
    /// </summary>
    public static IMvcBuilder AddNotificationsControllers(this IMvcBuilder mvc)
    {
        mvc.Services.AddScoped<INotificationDelivery, HubNotificationDelivery>();
        return mvc.AddApplicationPart(typeof(NotificationsApiExtensions).Assembly);
    }
}
