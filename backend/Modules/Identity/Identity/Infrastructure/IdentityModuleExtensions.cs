using Identity.Contracts;
using Identity.Core;
using Identity.Infrastructure.Cleanup;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Identity.Infrastructure;

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IdentityModuleDbContext>(configuration, "identity");
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<JwtTokenFactory>();
        services.AddScoped<IIdentityApi, IdentityApi>();
        services.AddScoped<EmailConfirmation>();
        services.AddScoped<PasswordReset>();
        services.AddScoped<VenueInvitation>();
        services.AddScoped<UnconfirmedAccountRemoval>();
        services.AddHostedService<IdentityModuleInitializer>();
        // Registered after the initializer, so the first run finds the migrated schema.
        services.AddHostedService<UnconfirmedAccountsCleanup>();

        // The confirmation tokens are protected with the data protection keys of ASP.NET Core.
        services.AddDataProtection();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Reset links expire after one hour, so they get a provider of their own.
                options.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityModuleDbContext>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<PasswordResetTokenProvider>(PasswordResetTokenProvider.ProviderName)
            .AddTokenProvider<VenueInvitationTokenProvider>(VenueInvitationTokenProvider.ProviderName);

        return services;
    }
}
