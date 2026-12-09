using Microsoft.AspNetCore.Identity;

namespace Identity.Core;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>
    /// When the user registered. Empty for accounts made before email confirmation existed:
    /// those count as confirmed and are never removed as unconfirmed.
    /// </summary>
    public DateTime? RegisteredAt { get; set; }
}
