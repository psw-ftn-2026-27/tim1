namespace Hospitality.Application.VenueNoticeReviewing;

// Hour is the local hour of entry. Occupied counts the people only of the notices that occupy places.
public sealed record VenueNoticeHourDto(int Hour, int Occupied, List<VenueNoticeDto> Notices);
