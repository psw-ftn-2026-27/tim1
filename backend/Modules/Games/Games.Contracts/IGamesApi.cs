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
    /// Returns the ended gastro challenges the venue has won, in no particular order. When several
    /// venues share the first place, each of them has won. Empty when the venue has won none.
    /// </summary>
    Task<List<WonGastroChallengeDto>> GetWonGastroChallengesAsync(Guid venueId);
}
