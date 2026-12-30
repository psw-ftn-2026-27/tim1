using Microsoft.EntityFrameworkCore;
using Social.Application.UserProfiles;
using Social.Domain.UserProfiles;

namespace Social.Infrastructure.Persistence.UserProfiles;

internal sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly SocialDbContext _dbContext;

    public UserProfileRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserProfile?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.UserProfiles.FirstOrDefaultAsync(profile => profile.UserId == userId);
    }

    public void Add(UserProfile profile)
    {
        _dbContext.UserProfiles.Add(profile);
    }
}
