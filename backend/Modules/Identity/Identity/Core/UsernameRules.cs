using System.Text.RegularExpressions;

namespace Identity.Core;

/// <summary>
/// What a username may look like: 3 to 20 letters, digits, underscores and dots. Without an @ a
/// username can never look like an e-mail, so sign-in can tell the two apart. Identity itself
/// keeps names unique regardless of letter case. Accounts made before usernames existed had their
/// e-mail as their name; IdentityModuleInitializer gives them a name made by FromEmail.
/// </summary>
public static class UsernameRules
{
    public const string Description =
        "A username has 3 to 20 characters: letters without diacritics, digits, underscores and dots.";

    public const int MaxLength = 20;

    private const int MinLength = 3;

    private static readonly Regex Allowed = new($"^[A-Za-z0-9_.]{{{MinLength},{MaxLength}}}$");
    private static readonly Regex Disallowed = new("[^A-Za-z0-9_.]");

    public static bool IsValid(string? username)
    {
        return username is not null && Allowed.IsMatch(username);
    }

    /// <summary>
    /// Makes a valid username from the part of the address before the @. Whether the name is
    /// already taken is for the caller to check.
    /// </summary>
    public static string FromEmail(string email)
    {
        var username = Disallowed.Replace(email.Split('@')[0], "");
        if (username.Length < MinLength)
        {
            return $"user_{username}";
        }
        return username[..Math.Min(username.Length, MaxLength)];
    }
}
