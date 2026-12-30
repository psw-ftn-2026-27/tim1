using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Core;

/// <summary>
/// Deletes the accounts whose address was not confirmed within seven days of registration.
/// Accounts without a registration time come from before email confirmation and are never
/// deleted here, and neither are accounts without a password: those belong to invited venues
/// that have not opened their link yet. UnconfirmedAccountsCleanup runs it once a day.
/// </summary>
public sealed class UnconfirmedAccountRemoval
{
    public static readonly TimeSpan ConfirmationPeriod = TimeSpan.FromDays(7);

    private readonly UserManager<ApplicationUser> _userManager;

    public UnconfirmedAccountRemoval(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task RemoveExpiredAsync()
    {
        var registeredBefore = DateTime.UtcNow - ConfirmationPeriod;
        var expired = await _userManager.Users
            .Where(user => !user.EmailConfirmed && user.PasswordHash != null
                && user.RegisteredAt != null && user.RegisteredAt < registeredBefore)
            .ToListAsync();

        foreach (var user in expired)
        {
            await _userManager.DeleteAsync(user);
        }
    }
}
