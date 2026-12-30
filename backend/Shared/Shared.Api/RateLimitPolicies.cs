namespace Shared.Api;

/// <summary>
/// Names of the rate limits that Host.Api registers. An action opened to visitors without an
/// account that writes data or sends mail carries
/// [EnableRateLimiting(RateLimitPolicies.PublicForm)].
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>A few requests an hour from one network address; the next one gets 429.</summary>
    public const string PublicForm = "PublicForm";
}
