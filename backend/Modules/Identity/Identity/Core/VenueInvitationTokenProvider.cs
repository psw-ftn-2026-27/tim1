using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Core;

/// <summary>
/// Makes and checks the tokens of venue invitations. Like <see cref="PasswordResetTokenProvider"/>
/// it has its own options, because an invitation arrives unexpectedly and must last for days,
/// while a reset link the user has just asked for stays short.
/// </summary>
public sealed class VenueInvitationTokenProvider : DataProtectorTokenProvider<ApplicationUser>
{
    public const string ProviderName = "VenueInvitation";

    public VenueInvitationTokenProvider(
        IDataProtectionProvider dataProtectionProvider,
        IOptions<VenueInvitationTokenProviderOptions> options,
        ILogger<DataProtectorTokenProvider<ApplicationUser>> logger)
        : base(dataProtectionProvider, options, logger)
    {
    }
}

public sealed class VenueInvitationTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public VenueInvitationTokenProviderOptions()
    {
        Name = VenueInvitationTokenProvider.ProviderName;
        TokenLifespan = TimeSpan.FromDays(7);
    }
}
