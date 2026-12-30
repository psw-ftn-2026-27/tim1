using Hospitality.Domain.PartnershipApplications;

namespace Hospitality.Application.PartnershipReview;

/// <summary>What narrows the list of applications; without a status it holds all of them.</summary>
public sealed record ApplicationFilterDto(ApplicationStatus? Status = null);
