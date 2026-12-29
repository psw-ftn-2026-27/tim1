using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Shared.Api;

namespace Host.Api;

/// <summary>
/// Limits how many times an hour one network address may send a public form. The number comes
/// from RateLimiting:PublicFormRequestsPerHour. The refusal is ProblemDetails like every other
/// error, with a title the frontend shows.
/// </summary>
public static class PublicFormRateLimit
{
    public static IServiceCollection AddPublicFormRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        var requestsPerHour = configuration.GetValue("RateLimiting:PublicFormRequestsPerHour", 5);

        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(RateLimitPolicies.PublicForm, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = requestsPerHour,
                    Window = TimeSpan.FromHours(1)
                }));
            options.OnRejected = async (rejected, _) => await Results.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests,
                    title: "Poslali ste previše zahteva. Pokušajte ponovo za sat vremena.")
                .ExecuteAsync(rejected.HttpContext);
        });
    }
}
