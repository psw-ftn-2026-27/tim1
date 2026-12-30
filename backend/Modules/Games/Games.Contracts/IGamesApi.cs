namespace Games.Contracts;

/// <summary>
/// What Games offers to other modules.
/// </summary>
public interface IGamesApi
{
    /// <summary>
    /// Returns the sum of the experience points the user was awarded for all completed
    /// challenges, or 0 when the user has completed none.
    /// </summary>
    Task<int> GetTotalExperiencePointsAsync(Guid userId);

    /// <summary>
    /// Returns every challenge the user has completed, or an empty list when there are none.
    /// </summary>
    Task<List<CompletedChallengeDto>> GetCompletedChallengesAsync(Guid userId);

    /// <summary>
    /// Returns every postcard of the owner, the latest completed tour first, or an empty list
    /// when there are none. Postcards are private: the caller decides who may see them.
    /// </summary>
    Task<List<PostcardDto>> GetPostcardsAsync(Guid ownerId);

    /// <summary>
    /// Returns the photo of the owner's postcard, or null when the postcard does not belong to
    /// the owner or has no photo. The caller decides who may see it.
    /// </summary>
    Task<PostcardPhotoDto?> GetPostcardPhotoAsync(Guid ownerId, Guid postcardId);
}
