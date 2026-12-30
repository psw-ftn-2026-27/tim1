using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;

namespace Hospitality.Application.PartnershipApplications;

public sealed record PartnershipApplicationDto(
    Guid Id,
    string VenueName,
    VenueType VenueType,
    string Address,
    double Latitude,
    double Longitude,
    string ContactName,
    string Email,
    string Phone,
    string? Message,
    DateTime SubmittedAt,
    ApplicationStatus Status,
    DateTime? DecidedAt,
    string? RejectionReason);
