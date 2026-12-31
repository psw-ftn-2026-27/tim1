using Exploration.Domain.TourBookings;

namespace Exploration.Application.TourScheduling;

// EntryAt is in UTC. The venue name is null when Hospitality no longer has the venue.
public sealed record VenueNoticeDto(Guid VenueId, string? VenueName, DateTime EntryAt, NoticeStatus Status);
