namespace Identity.Contracts;

/// <summary>
/// Platform users for other modules: reading them, changing a username, and opening an account for
/// a venue. DisplayName is the username, never the e-mail.
/// </summary>
public interface IIdentityApi
{
    /// <summary>
    /// Returns one page of users whose display name contains the text, ignoring letter case.
    /// Empty text matches every user. Page is at least 1, pageSize is clamped to 1..50.
    /// </summary>
    Task<IdentityUserPageDto> SearchUsersAsync(string text, int page, int pageSize);

    /// <summary>
    /// Returns the users found for the given IDs. IDs that belong to no user are omitted.
    /// </summary>
    Task<List<IdentityUserDto>> GetUsersAsync(IReadOnlyCollection<Guid> userIds);

    /// <summary>
    /// Returns the email address of the user, or null when no user has the ID. Use it to send the
    /// user a mail; DisplayName is the username, meant for showing the user.
    /// </summary>
    Task<string?> GetEmailAsync(Guid userId);

    /// <summary>
    /// Returns the IDs of all administrators, to notify them of something that waits for them.
    /// </summary>
    Task<List<Guid>> GetAdministratorIdsAsync();

    /// <summary>
    /// Returns true when the account exists and has the role "explorer".
    /// </summary>
    Task<bool> IsExplorerAsync(Guid userId);

    /// <summary>
    /// Changes the username of the account. The same name changes nothing, and a user may change
    /// only the letter case of their own. A name that is taken, regardless of letter case, or that
    /// breaks the rules is refused with a DomainException; an unknown user with a
    /// NotFoundException. The old name is free at once. Whether the caller may change this account
    /// is for the calling module to check.
    /// </summary>
    Task ChangeUsernameAsync(Guid userId, string username);

    /// <summary>
    /// Creates an account with the role "venue" and no password, under the ID the caller chose.
    /// Repeating the call with the same ID creates nothing new and keeps the first username. A
    /// username or address that is taken, or a username that breaks the rules, is refused with a
    /// DomainException. Sends no mail.
    /// </summary>
    Task CreateVenueAccountAsync(Guid userId, string username, string email);

    /// <summary>
    /// Mails the owner their username and a link for setting the first password, valid for seven
    /// days. Every earlier link stops working. Refused with a DomainException once the account
    /// has a password.
    /// </summary>
    Task SendVenueInvitationAsync(Guid userId);
}
