namespace Hospitality.Application.VenueNoticeReviewing;

// Capacity is null when the owner has not entered it. Only the hours with notices are listed, in order.
public sealed record VenueNoticesDayDto(DateOnly Day, int? Capacity, List<VenueNoticeHourDto> Hours);
