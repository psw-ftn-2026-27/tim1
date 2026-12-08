using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Notifications.Application.NotificationCleanup;

namespace Notifications.Infrastructure.Cleanup;

/// <summary>
/// Runs the cleanup once at startup and then once a day, so notifications read more than
/// seven days ago are deleted even for users who never open the list again.
/// The stopping token is forwarded to Task.Delay only, so stopping the host does not wait a day.
/// </summary>
internal sealed class LongReadNotificationsCleanup : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private readonly IServiceProvider _serviceProvider;

    public LongReadNotificationsCleanup(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var cleanup = scope.ServiceProvider.GetRequiredService<NotificationCleanupService>();
                await cleanup.RemoveLongReadAsync();
            }
            await Task.Delay(Interval, stoppingToken);
        }
    }
}
