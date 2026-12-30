using Hospitality.Application.PartnershipApplications;
using Hospitality.Domain.PartnershipApplications;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Hospitality.Infrastructure.Persistence.PartnershipApplications;

internal sealed class PartnershipApplicationReadRepository : IPartnershipApplicationReadRepository
{
    private readonly HospitalityDbContext _dbContext;

    public PartnershipApplicationReadRepository(HospitalityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<PartnershipApplicationSummaryDto>> GetPageAsync(
        ApplicationStatus? status, int page, int pageSize)
    {
        var applications = _dbContext.PartnershipApplications
            .Where(application => status == null || application.Status == status);
        var totalCount = await applications.CountAsync();

        var items = await applications
            .OrderByDescending(application => application.SubmittedAt)
            .ThenBy(application => application.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(application => new PartnershipApplicationSummaryDto(
                application.Id,
                application.VenueName,
                application.VenueType,
                application.Address,
                application.ContactName,
                application.SubmittedAt,
                application.Status))
            .ToListAsync();

        return new PageResult<PartnershipApplicationSummaryDto>(items, totalCount);
    }

    public Task<PartnershipApplicationDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.PartnershipApplications
            .Where(application => application.Id == id)
            .Select(application => new PartnershipApplicationDto(
                application.Id,
                application.VenueName,
                application.VenueType,
                application.Address,
                application.Location.Latitude,
                application.Location.Longitude,
                application.ContactName,
                application.Email,
                application.Phone,
                application.Message,
                application.SubmittedAt,
                application.Status,
                application.DecidedAt,
                application.RejectionReason))
            .FirstOrDefaultAsync();
    }
}
