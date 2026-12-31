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
    /// Returns null unless the session belongs to the user and is completed.
    /// The first completion of the same tour is ordered by completion time, then session ID.
    /// Its required keypoint count is null when it was not recorded.
    /// </summary>
    Task<CompletedTourSessionDto?> GetCompletedTourSessionAsync(Guid userId, Guid sessionId);

    /// <summary>
    /// The notices of a venue for a day ("najave lokala za dan"): every notice whose entry falls on
    /// the given local day in Serbia (Europe/Belgrade), in any state, ordered by entry time.
    /// </summary>
    Task<List<VenueDayNoticeDto>> GetVenueNoticesAsync(Guid venueId, DateOnly localDay);

    /// <summary>
    /// The venue confirms a notice ("potvrda najave u lokalu"). Throws NotFoundException when the
    /// notice does not exist or belongs to another venue, and DomainException when it is not pending
    /// or its departure has come.
    /// </summary>
    Task ConfirmVenueNoticeAsync(Guid noticeId, Guid venueId);

    /// <summary>
    /// The venue rejects a notice ("odbijanje najave u lokalu"); every other notice of the booking is
    /// cancelled. Throws like <see cref="ConfirmVenueNoticeAsync"/>.
    /// </summary>
    Task RejectVenueNoticeAsync(Guid noticeId, Guid venueId);
}
