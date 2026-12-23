using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    /// <summary>
    /// Registers the one mail queue of the application and the background service that sends it.
    /// Called once, by Host.Api; modules only ask for IEmailSender.
    /// </summary>
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(EmailSettings.Read(configuration));
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailSender>(provider => provider.GetRequiredService<EmailQueue>());
        services.AddHostedService<EmailDispatcher>();
        return services;
    }
}
