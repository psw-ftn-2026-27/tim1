using Identity.Core.DTOs;
using Microsoft.AspNetCore.Identity;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.Email;

namespace Identity.Core;

/// <summary>
/// Opens an account for a venue the platform cooperates with. The account starts without a
/// password; its owner sets the first one through a link sent to their address, so no password
/// ever travels by mail. The link is valid for seven days and only while the security stamp stays
/// the same: a new link and the first password both change the stamp.
/// </summary>
public sealed class VenueInvitation
{
    public const string Role = "venue";

    private static readonly EmailTemplate Template =
        EmailTemplate.FromResource(typeof(VenueInvitation).Assembly, "Identity.Core.Emails.VenueInvitation.html");

    private const string TokenPurpose = "VenueInvitation";
    private const string InvalidLink = "The invitation link is invalid or has expired.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly EmailSettings _emailSettings;

    public VenueInvitation(UserManager<ApplicationUser> userManager, IEmailSender emailSender, EmailSettings emailSettings)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _emailSettings = emailSettings;
    }

    /// <summary>
    /// Creates the account under the ID the caller chose. When it already exists the call only
    /// makes sure it has the role, so a caller whose own save failed can safely repeat it.
    /// </summary>
    public async Task CreateAccountAsync(Guid userId, string username, string email)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            if (!UsernameRules.IsValid(username))
            {
                throw new DomainException(UsernameRules.Description);
            }

            // Without RegisteredAt the account would count as an old one and be confirmed at startup.
            user = new ApplicationUser { Id = userId, UserName = username, Email = email, RegisteredAt = DateTime.UtcNow };
            EnsureSucceeded(await _userManager.CreateAsync(user));
        }

        if (!await _userManager.IsInRoleAsync(user, Role))
        {
            EnsureSucceeded(await _userManager.AddToRoleAsync(user, Role));
        }
    }

    /// <summary>
    /// Sends a link for the first password and makes every earlier one invalid. An account that
    /// has a password is refused: its owner uses the password reset instead.
    /// </summary>
    public async Task SendAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException($"User {userId} does not exist.");
        if (user.PasswordHash is not null)
        {
            throw new DomainException("The account is already activated.");
        }

        await _userManager.UpdateSecurityStampAsync(user);
        var token = await _userManager.GenerateUserTokenAsync(user, VenueInvitationTokenProvider.ProviderName, TokenPurpose);
        var link = $"{_emailSettings.ClientBaseUrl}/accept-invitation?userId={user.Id}&token={Uri.EscapeDataString(token)}";
        var body = Template.Render(new Dictionary<string, string>
        {
            ["Username"] = user.UserName!,
            ["Link"] = link
        });
        _emailSender.Send(new EmailMessage(user.Email!, "Dobrodošli u saradnju sa platformom Explorer", body));
    }

    /// <summary>
    /// Sets the first password. The link came to the account's address, so the address is
    /// confirmed in the same save.
    /// </summary>
    public async Task AcceptAsync(AcceptInvitationDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId.ToString())
            ?? throw new DomainException(InvalidLink);
        if (!await _userManager.VerifyUserTokenAsync(
                user, VenueInvitationTokenProvider.ProviderName, TokenPurpose, dto.Token))
        {
            throw new DomainException(InvalidLink);
        }

        user.EmailConfirmed = true;
        EnsureSucceeded(await _userManager.AddPasswordAsync(user, dto.Password));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new DomainException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
