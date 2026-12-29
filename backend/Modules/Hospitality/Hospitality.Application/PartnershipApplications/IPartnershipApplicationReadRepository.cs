using Hospitality.Domain.PartnershipApplications;
using Shared.Domain;

namespace Hospitality.Application.PartnershipApplications;

public interface IPartnershipApplicationReadRepository
{
    /// <summary>One page of applications, newest first; without a status, of all of them.</summary>
    Task<PageResult<PartnershipApplicationSummaryDto>> GetPageAsync(ApplicationStatus? status, int page, int pageSize);

    Task<PartnershipApplicationDto?> GetByIdAsync(Guid id);
}
