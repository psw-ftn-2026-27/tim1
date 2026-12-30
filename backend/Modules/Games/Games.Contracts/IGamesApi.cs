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
}
