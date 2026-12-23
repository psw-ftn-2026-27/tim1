using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Shared.Api;

namespace Host.Api;

/// <summary>
/// Gives the 403 of the ConfirmedEmail policy a title the user can act on, as ProblemDetails like
/// every other error. The frontend shows that title, so module pages need no code of their own
/// for it. Every other authorization result goes to the framework's default handler.
/// </summary>
public sealed class ConfirmedEmailResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && IsMissingConfirmedEmail(authorizeResult))
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Potvrdite email adresu da biste nastavili.")
                .ExecuteAsync(context);
            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }

    private static bool IsMissingConfirmedEmail(PolicyAuthorizationResult authorizeResult)
    {
        var failedRequirements = authorizeResult.AuthorizationFailure?.FailedRequirements ?? [];
        return failedRequirements.Any(requirement =>
            requirement is ClaimsAuthorizationRequirement claim
            && claim.ClaimType == AuthorizationPolicies.EmailVerifiedClaim);
    }
}
