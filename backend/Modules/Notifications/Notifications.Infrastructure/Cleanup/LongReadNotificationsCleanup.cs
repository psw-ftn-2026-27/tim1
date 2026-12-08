using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<LongReadNotificationsCleanup> _logger;

    public LongReadNotificationsCleanup(IServiceProvider serviceProvider, ILogger<LongReadNotificationsCleanup> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RemoveLongReadAsync();
            await Task.Delay(Interval, stoppingToken);
        }
    }

    // An unhandled exception in a BackgroundService stops the whole host, so a database that is
    // down at startup would take the application with it. The next run tries again.
    private async Task RemoveLongReadAsync()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var cleanup = scope.ServiceProvider.GetRequiredService<NotificationCleanupService>();
            await cleanup.RemoveLongReadAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Removing long read notifications failed; it is tried again in a day.");
        }
    }
}
