using Games.Contracts;
using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.FollowRequests;
using Social.Application.Images;
using Social.Application.UserProfiles;

namespace Social.Application.ProfileViewing;

public sealed class ProfileViewingQueries
{
    private static readonly ProfileContentDto UneditedProfile = new(null, null, "", null);

    private readonly IUserProfileReadRepository _userProfileReadRepository;
    private readonly IFollowRequestReadRepository _followRequestReadRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IIdentityApi _identityApi;
    private readonly IGamesApi _gamesApi;

    public ProfileViewingQueries(
        IUserProfileReadRepository userProfileReadRepository,
        IFollowRequestReadRepository followRequestReadRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage,
        IIdentityApi identityApi,
        IGamesApi gamesApi)
    {
        _userProfileReadRepository = userProfileReadRepository;
        _followRequestReadRepository = followRequestReadRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
        _identityApi = identityApi;
        _gamesApi = gamesApi;
    }

    // Only explorers have a profile (P1). An explorer who has not saved it yet has an empty one (P2).
    public async Task<ProfileDto> GetProfileAsync(Guid viewerId, Guid userId)
    {
        if (!await _identityApi.IsExplorerAsync(userId))
        {
            throw new NotFoundException($"User {userId} has no profile.");
        }

        var users = await _identityApi.GetUsersAsync([userId]);
        var content = await _userProfileReadRepository.GetContentAsync(userId) ?? UneditedProfile;
        var counts = await _followRequestReadRepository.GetFollowCountsAsync(userId);
        var experiencePoints = await _gamesApi.GetTotalExperiencePointsAsync(userId);
        var relation = await _followRequestReadRepository.GetRelationAsync(viewerId, userId);

        return new ProfileDto(
            userId,
            users.FirstOrDefault()?.DisplayName ?? "",
            content.FirstName,
            content.LastName,
            content.Biography,
            content.PictureId,
            counts.FollowerCount,
            counts.FollowingCount,
            experiencePoints,
            relation.Relation,
            relation.RequestId);
    }

    /// <summary>Returns null when the user has no picture, which is not an error.</summary>
    public async Task<ImageContentDto?> GetPictureAsync(Guid userId)
    {
        var file = await _imageReadRepository.GetOfProfileAsync(userId);
        return file is null ? null : await _imageStorage.ReadAsync(file.StoredFileName);
    }
}
