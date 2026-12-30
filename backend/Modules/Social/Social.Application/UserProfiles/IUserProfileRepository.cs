using Social.Domain.UserProfiles;

namespace Social.Application.UserProfiles;

public interface IUserProfileRepository
{
    Task<UserProfile?> GetByUserIdAsync(Guid userId);
    void Add(UserProfile profile);
}
