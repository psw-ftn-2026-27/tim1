namespace Identity.Contracts;

/// <summary>
/// A user as other modules see them. DisplayName is the username (the e-mail for accounts made
/// before usernames existed).
/// </summary>
public sealed record IdentityUserDto(Guid Id, string DisplayName);
