namespace Exploration.Application.KeypointVenueLinking;

// The venue id of one keypoint as stored in Exploration, empty when the keypoint is not linked.
public sealed record KeypointVenueDto(Guid? VenueId);
