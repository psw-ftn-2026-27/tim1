using System.Text.RegularExpressions;

namespace Identity.Core;

/// <summary>
/// What a new username may look like: 3 to 20 letters, digits, underscores and dots. Without an
/// @ a new username can never look like an e-mail, which is what accounts made before usernames
/// carry as their name, and sign-in can tell a username from an address. Identity itself keeps names unique regardless of letter case.
/// The rule is checked at registration only, so those older accounts keep working.
/// </summary>
public static class UsernameRules
{
    public const string Description =
        "A username has 3 to 20 characters: letters without diacritics, digits, underscores and dots.";

    private static readonly Regex Allowed = new("^[A-Za-z0-9_.]{3,20}$");

    public static bool IsValid(string? username)
    {
        return username is not null && Allowed.IsMatch(username);
    }
}
