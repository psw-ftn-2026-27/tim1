using Hospitality.Application.PartnershipApplications;
using Hospitality.Domain.PartnershipApplications;
using Microsoft.EntityFrameworkCore;

namespace Hospitality.Infrastructure.Persistence.PartnershipApplications;

internal sealed class PartnershipApplicationRepository : IPartnershipApplicationRepository
{
    private readonly HospitalityDbContext _dbContext;

    public PartnershipApplicationRepository(HospitalityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PartnershipApplication?> GetByIdAsync(Guid id)
    {
        return _dbContext.PartnershipApplications.FirstOrDefaultAsync(application => application.Id == id);
    }

    public Task<bool> HasPendingAsync(string normalizedEmail)
    {
        return _dbContext.PartnershipApplications.AnyAsync(application =>
            application.Email == normalizedEmail && application.Status == ApplicationStatus.Pending);
    }

    public void Add(PartnershipApplication application)
    {
        _dbContext.PartnershipApplications.Add(application);
    }
}
