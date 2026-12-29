using Identity.Core;
using Identity.Core.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Identity.Api;

[ApiController]
[Route("api/identity")]
public sealed class IdentityController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenFactory _tokenFactory;
    private readonly EmailConfirmation _emailConfirmation;
    private readonly PasswordReset _passwordReset;
    private readonly VenueInvitation _venueInvitation;

    public IdentityController(
        UserManager<ApplicationUser> userManager,
        JwtTokenFactory tokenFactory,
        EmailConfirmation emailConfirmation,
        PasswordReset passwordReset,
        VenueInvitation venueInvitation)
    {
        _userManager = userManager;
        _tokenFactory = tokenFactory;
        _emailConfirmation = emailConfirmation;
        _passwordReset = passwordReset;
        _venueInvitation = venueInvitation;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AccessTokenDto>> Register(RegisterDto dto)
    {
        if (!UsernameRules.IsValid(dto.Username))
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: UsernameRules.Description);
        }

        var user = new ApplicationUser { UserName = dto.Username, Email = dto.Email, RegisteredAt = DateTime.UtcNow };
        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var reasons = string.Join(" ", result.Errors.Select(error => error.Description));
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: reasons);
        }

        await _userManager.AddToRoleAsync(user, "explorer");
        // The account is saved first; the mail only goes into the queue and cannot fail the registration.
        await _emailConfirmation.SendAsync(user);
        return new AccessTokenDto(_tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user)));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AccessTokenDto>> Login(LoginDto dto)
    {
        // A username never holds an @, so the text with one is an e-mail address.
        var user = dto.UsernameOrEmail.Contains('@')
            ? await _userManager.FindByEmailAsync(dto.UsernameOrEmail)
            : await _userManager.FindByNameAsync(dto.UsernameOrEmail);
        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid username, email or password.");
        }

        return new AccessTokenDto(_tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user)));
    }

    // Anonymous on purpose: the link from the mail may be opened in a browser where nobody is logged in.
    [HttpPost("email-confirmation")]
    public async Task<ActionResult<EmailConfirmationResultDto>> ConfirmEmail(ConfirmEmailDto dto)
    {
        return await _emailConfirmation.ConfirmAsync(dto);
    }

    [Authorize]
    [HttpPost("email-confirmation/resend")]
    public async Task<ActionResult> ResendConfirmation()
    {
        await _emailConfirmation.ResendAsync(User.GetUserId());
        return NoContent();
    }

    // A token carries the state of the account from the moment it was issued. After the address is
    // confirmed the client asks for a new one, so the email_verified claim is up to date.
    [Authorize]
    [HttpPost("token")]
    public async Task<ActionResult<AccessTokenDto>> RefreshToken()
    {
        var user = await _userManager.FindByIdAsync(User.GetUserId().ToString());
        if (user is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "The account no longer exists.");
        }

        return new AccessTokenDto(_tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user)));
    }

    // Always 204, whether the account exists or not, so the form tells nothing about who is registered.
    [HttpPost("password/forgot")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        await _passwordReset.RequestAsync(dto);
        return NoContent();
    }

    [HttpPost("password/reset")]
    public async Task<ActionResult> ResetPassword(ResetPasswordDto dto)
    {
        await _passwordReset.ResetAsync(dto);
        return NoContent();
    }

    // Anonymous on purpose: the owner of an invited account cannot sign in before setting a password.
    [HttpPost("invitation/accept")]
    public async Task<ActionResult> AcceptInvitation(AcceptInvitationDto dto)
    {
        await _venueInvitation.AcceptAsync(dto);
        return NoContent();
    }
}
