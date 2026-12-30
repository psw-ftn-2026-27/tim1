namespace Exploration.Contracts;

/// <summary>
/// What Exploration offers to other modules.
/// </summary>
public interface IExplorationApi
{
    /// <summary>
    /// Returns the user's most recently saved position. Returns null when the user has
    /// no saved position. Reading failures propagate to the caller.
    /// </summary>
    Task<UserPositionDto?> GetCurrentPositionAsync(Guid userId);

    /// <summary>
    /// Validates and saves the explorer's simulated position using the same rules as the I21 simulator.
    /// The caller supplies the authenticated explorer's ID.
    /// </summary>
    Task SaveCurrentPositionAsync(Guid userId, double? latitude, double? longitude);

    /// <summary>
    /// Returns every walk of the user through a tour, active, completed and abandoned, or an
    /// empty list when the user has started none. Nothing is counted or merged; the caller does that.
    /// </summary>
    Task<List<TourVisitDto>> GetTravelHistoryAsync(Guid userId);

    /// <summary>
    /// Returns null unless the session belongs to the user and is completed.
    /// The first completion of the same tour is ordered by completion time, then session ID.
    /// Its required keypoint count is null when it was not recorded.
    /// </summary>
    Task<CompletedTourSessionDto?> GetCompletedTourSessionAsync(Guid userId, Guid sessionId);
}
