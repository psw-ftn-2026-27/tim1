using Microsoft.Extensions.DependencyInjection;

namespace Search.Api;

public static class SearchApiExtensions
{
    public static IMvcBuilder AddSearchControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(SearchApiExtensions).Assembly);
    }
}
