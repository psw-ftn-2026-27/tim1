namespace Hospitality.Application.VenueNoticeReviewing;

// EntryAt is the local time in Serbia. CanBeDecided is true while the owner can still confirm or
// reject the notice.
public sealed record VenueNoticeDto(Guid Id, string TourName, TimeOnly EntryAt, int People, NoticeStatus Status, bool CanBeDecided);
