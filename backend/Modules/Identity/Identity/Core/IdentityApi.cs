using Identity.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Core;

internal sealed class IdentityApi : IIdentityApi
{
    private const int MaxPageSize = 50;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly VenueInvitation _venueInvitation;

    public IdentityApi(UserManager<ApplicationUser> userManager, VenueInvitation venueInvitation)
    {
        _userManager = userManager;
        _venueInvitation = venueInvitation;
    }

    public async Task<IdentityUserPageDto> SearchUsersAsync(string text, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var users = _userManager.Users;
        if (!string.IsNullOrWhiteSpace(text))
        {
            var escaped = text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            users = users.Where(user => EF.Functions.ILike(user.UserName!, $"%{escaped}%", "\\"));
        }

        var totalCount = await users.CountAsync();
        var items = await users
            .OrderBy(user => user.UserName)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new IdentityUserDto(user.Id, user.UserName!))
            .ToListAsync();

        return new IdentityUserPageDto(items, totalCount);
    }

    public async Task<List<IdentityUserDto>> GetUsersAsync(IReadOnlyCollection<Guid> userIds)
    {
        return await _userManager.Users
            .Where(user => userIds.Contains(user.Id))
            .Select(user => new IdentityUserDto(user.Id, user.UserName!))
            .ToListAsync();
    }

    public async Task<string?> GetEmailAsync(Guid userId)
    {
        return await _userManager.Users
            .Where(user => user.Id == userId)
            .Select(user => user.Email)
            .SingleOrDefaultAsync();
    }

    public async Task<List<Guid>> GetAdministratorIdsAsync()
    {
        var administrators = await _userManager.GetUsersInRoleAsync("administrator");
        return administrators.Select(user => user.Id).ToList();
    }

    public async Task<bool> IsExplorerAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is not null && await _userManager.IsInRoleAsync(user, "explorer");
    }

    public Task CreateVenueAccountAsync(Guid userId, string username, string email)
    {
        return _venueInvitation.CreateAccountAsync(userId, username, email);
    }

    public Task SendVenueInvitationAsync(Guid userId)
    {
        return _venueInvitation.SendAsync(userId);
    }
}
