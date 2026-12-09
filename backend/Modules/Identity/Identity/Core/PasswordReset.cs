using Identity.Core.DTOs;
using Microsoft.AspNetCore.Identity;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.Email;

namespace Identity.Core;

/// <summary>
/// Lets a user who forgot their password set a new one through a link sent to their address.
/// The token is valid for one hour and only while the user's security stamp stays the same.
/// Setting a new password changes the stamp, so the used link and every earlier one stop working.
/// </summary>
public sealed class PasswordReset
{
    private static readonly EmailTemplate ResetTemplate =
        EmailTemplate.FromResource(typeof(PasswordReset).Assembly, "Identity.Core.Emails.ResetPassword.html");
    private static readonly EmailTemplate ChangedTemplate =
        EmailTemplate.FromResource(typeof(PasswordReset).Assembly, "Identity.Core.Emails.PasswordChanged.html");

    private const string InvalidLink = "The password reset link is invalid or has expired.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly EmailSettings _emailSettings;

    public PasswordReset(UserManager<ApplicationUser> userManager, IEmailSender emailSender, EmailSettings emailSettings)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _emailSettings = emailSettings;
    }

    /// <summary>
    /// Sends a reset link when an account with the address exists, and does nothing otherwise.
    /// The caller answers the same in both cases, so the form tells nothing about who is registered.
    /// </summary>
    public async Task RequestAsync(ForgotPasswordDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user is null)
        {
            return;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = $"{_emailSettings.ClientBaseUrl}/reset-password?userId={user.Id}&token={Uri.EscapeDataString(token)}";
        var body = ResetTemplate.Render(new Dictionary<string, string>
        {
            ["Email"] = user.Email!,
            ["Link"] = link
        });
        _emailSender.Send(new EmailMessage(user.Email!, "Nova lozinka za Explorer", body));
    }

    /// <summary>
    /// Sets the new password. The link came to the account's address, so the address is confirmed
    /// as well. A wrong, used or expired link, and a password that breaks the rules, are refused.
    /// </summary>
    public async Task ResetAsync(ResetPasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId.ToString())
            ?? throw new DomainException(InvalidLink);

        var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
        if (!result.Succeeded)
        {
            var invalidToken = result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken));
            throw new DomainException(invalidToken
                ? InvalidLink
                : string.Join(" ", result.Errors.Select(error => error.Description)));
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
        }

        var body = ChangedTemplate.Render(new Dictionary<string, string> { ["Email"] = user.Email! });
        _emailSender.Send(new EmailMessage(user.Email!, "Lozinka je promenjena", body));
    }
}
