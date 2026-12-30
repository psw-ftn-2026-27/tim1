using Identity.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Identity.Infrastructure;

internal sealed class IdentityModuleInitializer : IHostedService
{
    internal static readonly string[] Roles = ["administrator", "explorer", VenueInvitation.Role];

    private const string DemoPassword = "Password1!";

    private static readonly (Guid Id, string Username, string Email, string Role)[] DemoUsers =
    [
        (Guid.Parse("10000000-0000-0000-0000-000000000001"), "admin1", "admin1@explorer.dev", "administrator"),
        (Guid.Parse("10000000-0000-0000-0000-000000000002"), "admin2", "admin2@explorer.dev", "administrator"),
        (Guid.Parse("20000000-0000-0000-0000-000000000001"), "explorer1", "explorer1@explorer.dev", "explorer"),
        (Guid.Parse("20000000-0000-0000-0000-000000000002"), "explorer2", "explorer2@explorer.dev", "explorer"),
        (Guid.Parse("20000000-0000-0000-0000-000000000003"), "explorer3", "explorer3@explorer.dev", "explorer")
    ];

    private readonly IServiceProvider _serviceProvider;
    private readonly IHostEnvironment _environment;

    public IdentityModuleInitializer(IServiceProvider serviceProvider, IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider;
        _environment = environment;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        await dbContext.Database.MigrateAsync();

        // Accounts made before email confirmation existed have no registration time and count as
        // confirmed, so their owners keep every right they had.
        await dbContext.Users
            .Where(user => user.RegisteredAt == null && !user.EmailConfirmed)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.EmailConfirmed, true));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await AssignMissingUsernamesAsync(userManager);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        if (_environment.IsDevelopment() && !await dbContext.Users.AnyAsync())
        {
            foreach (var (id, username, email, role) in DemoUsers)
            {
                var user = new ApplicationUser { Id = id, UserName = username, Email = email, EmailConfirmed = true };
                await userManager.CreateAsync(user, DemoPassword);
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // Accounts made before usernames existed have their e-mail as their name. Each gets a username
    // made from that address, once: afterwards no name holds an @ and the next start finds none.
    private static async Task AssignMissingUsernamesAsync(UserManager<ApplicationUser> userManager)
    {
        var users = await userManager.Users
            .Where(user => user.UserName!.Contains("@"))
            .OrderBy(user => user.UserName)
            .ToListAsync();

        foreach (var user in users)
        {
            user.UserName = await FindFreeUsernameAsync(userManager, UsernameRules.FromEmail(user.Email!));
            // Unlike SetUserNameAsync, UpdateAsync keeps the security stamp, so the links already
            // mailed to the user stay valid.
            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"User {user.Id} could not get a username: {string.Join(" ", result.Errors.Select(error => error.Description))}");
            }
        }
    }

    // A taken name gets the smallest free number, and is shortened when the two together would be
    // too long.
    private static async Task<string> FindFreeUsernameAsync(UserManager<ApplicationUser> userManager, string username)
    {
        var candidate = username;
        for (var number = 1; await userManager.FindByNameAsync(candidate) is not null; number++)
        {
            var suffix = number.ToString();
            candidate = username[..Math.Min(username.Length, UsernameRules.MaxLength - suffix.Length)] + suffix;
        }
        return candidate;
    }
}
