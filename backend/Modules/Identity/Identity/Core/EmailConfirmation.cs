using Identity.Core.DTOs;
using Microsoft.AspNetCore.Identity;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.Email;

namespace Identity.Core;

/// <summary>
/// Proves that an address belongs to its user: sends a link with a token and confirms the
/// account when the link comes back. The token is made and checked by ASP.NET Core Identity;
/// it is valid for 24 hours and only while the user's security stamp stays the same, so a new
/// link (which changes the stamp) makes every earlier one invalid.
/// </summary>
public sealed class EmailConfirmation
{
    private static readonly EmailTemplate Template =
        EmailTemplate.FromResource(typeof(EmailConfirmation).Assembly, "Identity.Core.Emails.ConfirmEmail.html");

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly EmailSettings _emailSettings;

    public EmailConfirmation(UserManager<ApplicationUser> userManager, IEmailSender emailSender, EmailSettings emailSettings)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _emailSettings = emailSettings;
    }

    /// <summary>Hands a mail with a fresh confirmation link to the mail queue.</summary>
    public async Task SendAsync(ApplicationUser user)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = $"{_emailSettings.ClientBaseUrl}/confirm-email?userId={user.Id}&token={Uri.EscapeDataString(token)}";
        var body = Template.Render(new Dictionary<string, string>
        {
            ["Email"] = user.Email!,
            ["Link"] = link
        });
        _emailSender.Send(new EmailMessage(user.Email!, "Potvrdite email adresu", body));
    }

    /// <summary>
    /// Changes the security stamp, so every link sent so far stops working, and sends a new one.
    /// An account that is already confirmed gets nothing.
    /// </summary>
    public async Task ResendAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException($"User {userId} does not exist.");
        if (user.EmailConfirmed)
        {
            return;
        }

        await _userManager.UpdateSecurityStampAsync(user);
        await SendAsync(user);
    }

    /// <summary>
    /// Confirms the account the link belongs to. A link for an account that is already confirmed
    /// changes nothing. A wrong, replaced or expired link, and a link of an unknown user, are
    /// refused alike, so the answer tells nothing about which accounts exist.
    /// </summary>
    public async Task<EmailConfirmationResultDto> ConfirmAsync(ConfirmEmailDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId.ToString())
            ?? throw new DomainException("The confirmation link is invalid or has expired.");
        if (user.EmailConfirmed)
        {
            return new EmailConfirmationResultDto(WasAlreadyConfirmed: true);
        }

        var result = await _userManager.ConfirmEmailAsync(user, dto.Token);
        if (!result.Succeeded)
        {
            throw new DomainException("The confirmation link is invalid or has expired.");
        }
        return new EmailConfirmationResultDto(WasAlreadyConfirmed: false);
    }
}
