namespace Exploration.Contracts;

/// <summary>
/// A notice of a venue for a day. EntryTime is the local time in Serbia. Status is the state at
/// the moment of the request; OccupiesPlaces tells whether the group counts in the hour of its
/// entry, and CanBeDecided whether the venue can still confirm or reject the notice.
/// </summary>
public sealed record VenueDayNoticeDto(
    Guid NoticeId,
    string TourName,
    TimeOnly EntryTime,
    int People,
    VenueNoticeStatus Status,
    bool OccupiesPlaces,
    bool CanBeDecided);
