using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Search.Application.GlobalSearch;

namespace Search.Infrastructure;

public static class SearchModuleExtensions
{
    // Search owns no data, so there is no DbContext, initializer, or migration to register.
    // The sources it composes are registered by the modules that own them.
    public static IServiceCollection AddSearchModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<GlobalSearchQueries>();
        return services;
    }
}
