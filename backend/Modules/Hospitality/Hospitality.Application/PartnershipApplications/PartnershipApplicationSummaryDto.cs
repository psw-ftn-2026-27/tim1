using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;

namespace Hospitality.Application.PartnershipApplications;

public sealed record PartnershipApplicationSummaryDto(
    Guid Id,
    string VenueName,
    VenueType VenueType,
    string Address,
    string ContactName,
    DateTime SubmittedAt,
    ApplicationStatus Status);
