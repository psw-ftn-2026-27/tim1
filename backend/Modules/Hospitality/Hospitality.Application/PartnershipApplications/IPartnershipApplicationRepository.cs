using Hospitality.Domain.PartnershipApplications;

namespace Hospitality.Application.PartnershipApplications;

public interface IPartnershipApplicationRepository
{
    Task<PartnershipApplication?> GetByIdAsync(Guid id);

    /// <summary>The address in the form of <see cref="PartnershipApplication.NormalizeEmail"/>.</summary>
    Task<bool> HasPendingAsync(string normalizedEmail);

    void Add(PartnershipApplication application);
}
