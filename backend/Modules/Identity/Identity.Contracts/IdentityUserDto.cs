namespace Identity.Contracts;

/// <summary>
/// A user as other modules see them. DisplayName is the username, never the e-mail.
/// </summary>
public sealed record IdentityUserDto(Guid Id, string DisplayName);
