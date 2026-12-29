using Hospitality.Domain;

namespace Hospitality.Application.PartnershipApplying;

/// <summary>Without both coordinates the application is refused: the applicant did not mark the venue.</summary>
public sealed record SubmitApplicationDto(
    string VenueName,
    VenueType VenueType,
    string Address,
    double? Latitude,
    double? Longitude,
    string ContactName,
    string Email,
    string Phone,
    string? Message);
