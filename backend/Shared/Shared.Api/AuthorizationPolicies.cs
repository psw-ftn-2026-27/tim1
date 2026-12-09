namespace Shared.Api;

/// <summary>
/// Names of the authorization policies that Host.Api registers. A controller action that only a
/// user with a confirmed email address may call carries
/// [Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)].
/// </summary>
public static class AuthorizationPolicies
{
    public const string ConfirmedEmail = "ConfirmedEmail";

    /// <summary>The claim Identity writes into every token: "true" once the address is confirmed.</summary>
    public const string EmailVerifiedClaim = "email_verified";
}
