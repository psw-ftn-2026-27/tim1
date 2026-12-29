using Microsoft.EntityFrameworkCore;
using Social.Application.ProfileViewing;
using Social.Application.UserProfiles;

namespace Social.Infrastructure.Persistence.UserProfiles;

internal sealed class UserProfileReadRepository : IUserProfileReadRepository
{
    private readonly SocialDbContext _dbContext;

    public UserProfileReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ProfileContentDto?> GetContentAsync(Guid userId)
    {
        return _dbContext.UserProfiles
            .Where(profile => profile.UserId == userId)
            .Select(profile => new ProfileContentDto(
                profile.Name == null ? null : profile.Name.FirstName,
                profile.Name == null ? null : profile.Name.LastName,
                profile.Biography,
                profile.PictureId))
            .FirstOrDefaultAsync();
    }
}
