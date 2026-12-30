using Social.Application.ProfileViewing;

namespace Social.Application.UserProfiles;

public interface IUserProfileReadRepository
{
    /// <summary>Returns null when the user has not saved a profile yet.</summary>
    Task<ProfileContentDto?> GetContentAsync(Guid userId);
}
