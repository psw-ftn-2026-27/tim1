using Hospitality.Application.PartnershipApplications;
using Hospitality.Domain.PartnershipApplications;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.PartnershipReview;

public sealed class PartnershipReviewQueries
{
    private readonly IPartnershipApplicationReadRepository _applicationReadRepository;

    public PartnershipReviewQueries(IPartnershipApplicationReadRepository applicationReadRepository)
    {
        _applicationReadRepository = applicationReadRepository;
    }

    public Task<PageResult<PartnershipApplicationSummaryDto>> GetApplicationsAsync(
        ApplicationStatus? status, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _applicationReadRepository.GetPageAsync(status, page, pageSize);
    }

    public async Task<PartnershipApplicationDto> GetApplicationAsync(Guid id)
    {
        return await _applicationReadRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Application {id} does not exist.");
    }
}
