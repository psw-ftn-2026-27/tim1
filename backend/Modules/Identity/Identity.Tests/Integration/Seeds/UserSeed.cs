using Identity.Core;
using Microsoft.AspNetCore.Identity;
using Shared.Tests;

namespace Identity.Tests.Integration.Seeds;

/// <summary>
/// Explorer is a confirmed account. AnaJovic and MarkoNovak come from before email confirmation
/// (no registration time). RecentlyRegisteredUnconfirmed and LongUnconfirmed have not confirmed
/// their address, one day and eight days after registration. JelenaPetrovic registered with a
/// username of her own. LongInvitedVenue was invited eight days ago and has no password
/// yet. Every other account comes from before usernames and has its e-mail as one;
/// AleksandarJovanovic and AleksandarJovanovicFromWork share the part before the @.
/// Unlike feature-module seeds, these rows cannot come from a domain constructor:
/// Reseed inserts them straight into the database, bypassing UserManager, so the
/// normalized columns and the password hash must be filled in here.
/// </summary>
internal static class UserSeed
{
    public const string Password = "SuperSecret1!";

    private static readonly PasswordHasher<ApplicationUser> Hasher = new();

    public static readonly ApplicationUser Explorer = new()
    {
        Id = WellKnownUsers.Explorer,
        UserName = "explorer@test.com",
        NormalizedUserName = "EXPLORER@TEST.COM",
        Email = "explorer@test.com",
        NormalizedEmail = "EXPLORER@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "5f4a2f3e-8b1c-4d6e-9a0b-7c2d1e3f4a5b",
        EmailConfirmed = true,
        RegisteredAt = DateTime.UtcNow.AddDays(-30)
    };

    public static readonly ApplicationUser AnaJovic = new()
    {
        Id = Guid.Parse("10000000-0000-0000-0000-000000000001"),
        UserName = "ana.jovic@test.com",
        NormalizedUserName = "ANA.JOVIC@TEST.COM",
        Email = "ana.jovic@test.com",
        NormalizedEmail = "ANA.JOVIC@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "a1b2c3d4-8b1c-4d6e-9a0b-7c2d1e3f4a5b"
    };

    public static readonly ApplicationUser MarkoNovak = new()
    {
        Id = Guid.Parse("10000000-0000-0000-0000-000000000002"),
        UserName = "marko.novak@test.com",
        NormalizedUserName = "MARKO.NOVAK@TEST.COM",
        Email = "marko.novak@test.com",
        NormalizedEmail = "MARKO.NOVAK@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "b2c3d4e5-8b1c-4d6e-9a0b-7c2d1e3f4a5b"
    };

    public static readonly ApplicationUser RecentlyRegisteredUnconfirmed = new()
    {
        Id = Guid.Parse("30000000-0000-0000-0000-000000000001"),
        UserName = "new.tourist@test.com",
        NormalizedUserName = "NEW.TOURIST@TEST.COM",
        Email = "new.tourist@test.com",
        NormalizedEmail = "NEW.TOURIST@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "c3d4e5f6-8b1c-4d6e-9a0b-7c2d1e3f4a5b",
        RegisteredAt = DateTime.UtcNow.AddDays(-1)
    };

    public static readonly ApplicationUser LongUnconfirmed = new()
    {
        Id = Guid.Parse("30000000-0000-0000-0000-000000000002"),
        UserName = "fake.account@test.com",
        NormalizedUserName = "FAKE.ACCOUNT@TEST.COM",
        Email = "fake.account@test.com",
        NormalizedEmail = "FAKE.ACCOUNT@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "d4e5f6a7-8b1c-4d6e-9a0b-7c2d1e3f4a5b",
        RegisteredAt = DateTime.UtcNow.AddDays(-8)
    };

    public static readonly ApplicationUser JelenaPetrovic = new()
    {
        Id = Guid.Parse("10000000-0000-0000-0000-000000000003"),
        UserName = "jelena_p",
        NormalizedUserName = "JELENA_P",
        Email = "jelena.petrovic@test.com",
        NormalizedEmail = "JELENA.PETROVIC@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "e5f6a7b8-8b1c-4d6e-9a0b-7c2d1e3f4a5b",
        EmailConfirmed = true,
        RegisteredAt = DateTime.UtcNow.AddDays(-3)
    };

    public static readonly ApplicationUser AleksandarJovanovic = new()
    {
        Id = Guid.Parse("10000000-0000-0000-0000-000000000004"),
        UserName = "aleksandar.jovanovic.ns@test.com",
        NormalizedUserName = "ALEKSANDAR.JOVANOVIC.NS@TEST.COM",
        Email = "aleksandar.jovanovic.ns@test.com",
        NormalizedEmail = "ALEKSANDAR.JOVANOVIC.NS@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "b8c9d0e1-8b1c-4d6e-9a0b-7c2d1e3f4a5b"
    };

    public static readonly ApplicationUser AleksandarJovanovicFromWork = new()
    {
        Id = Guid.Parse("10000000-0000-0000-0000-000000000005"),
        UserName = "aleksandar.jovanovic.ns@work.com",
        NormalizedUserName = "ALEKSANDAR.JOVANOVIC.NS@WORK.COM",
        Email = "aleksandar.jovanovic.ns@work.com",
        NormalizedEmail = "ALEKSANDAR.JOVANOVIC.NS@WORK.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "c9d0e1f2-8b1c-4d6e-9a0b-7c2d1e3f4a5b"
    };

    public static readonly ApplicationUser Administrator = new()
    {
        Id = WellKnownUsers.Administrator,
        UserName = "administrator@test.com",
        NormalizedUserName = "ADMINISTRATOR@TEST.COM",
        Email = "administrator@test.com",
        NormalizedEmail = "ADMINISTRATOR@TEST.COM",
        PasswordHash = Hasher.HashPassword(null!, Password),
        SecurityStamp = "f6a7b8c9-8b1c-4d6e-9a0b-7c2d1e3f4a5b",
        EmailConfirmed = true
    };

    public static readonly ApplicationUser LongInvitedVenue = new()
    {
        Id = Guid.Parse("30000000-0000-0000-0000-000000000003"),
        UserName = "stari_mlin",
        NormalizedUserName = "STARI_MLIN",
        Email = "stari.mlin@test.com",
        NormalizedEmail = "STARI.MLIN@TEST.COM",
        SecurityStamp = "a7b8c9d0-8b1c-4d6e-9a0b-7c2d1e3f4a5b",
        RegisteredAt = DateTime.UtcNow.AddDays(-8)
    };

    public static readonly IdentityUserRole<Guid> ExplorerRole = new() { UserId = WellKnownUsers.Explorer, RoleId = RoleSeed.Explorer.Id };

    public static readonly IdentityUserRole<Guid> AdministratorRole = new() { UserId = WellKnownUsers.Administrator, RoleId = RoleSeed.Administrator.Id };

    public static object[] All => [Administrator, LongInvitedVenue, AdministratorRole, Explorer, AnaJovic, MarkoNovak, RecentlyRegisteredUnconfirmed, LongUnconfirmed, JelenaPetrovic, AleksandarJovanovic, AleksandarJovanovicFromWork, ExplorerRole];
}
