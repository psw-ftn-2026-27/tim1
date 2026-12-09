using Identity.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Cleanup;

/// <summary>
/// Runs UnconfirmedAccountRemoval once at startup and then once a day, the same way as
/// LongReadNotificationsCleanup in Notifications. The stopping token is forwarded to Task.Delay
/// only, so stopping the host does not wait a day.
/// </summary>
internal sealed class UnconfirmedAccountsCleanup : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<UnconfirmedAccountsCleanup> _logger;

    public UnconfirmedAccountsCleanup(IServiceProvider serviceProvider, ILogger<UnconfirmedAccountsCleanup> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RemoveExpiredAsync();
            await Task.Delay(Interval, stoppingToken);
        }
    }

    // An unhandled exception in a BackgroundService stops the whole host, so a database that is
    // down at startup would take the application with it. The next run tries again.
    private async Task RemoveExpiredAsync()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var removal = scope.ServiceProvider.GetRequiredService<UnconfirmedAccountRemoval>();
            await removal.RemoveExpiredAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Removing unconfirmed accounts failed; it is tried again in a day.");
        }
    }
}
