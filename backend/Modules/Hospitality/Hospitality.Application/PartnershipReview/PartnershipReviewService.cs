using Hospitality.Application.PartnershipApplications;
using Hospitality.Application.Venues;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Domain.Venues;
using Identity.Contracts;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.PartnershipReview;

public sealed class PartnershipReviewService
{
    private readonly IPartnershipApplicationRepository _applicationRepository;
    private readonly IVenueRepository _venueRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IApplicationMailer _applicationMailer;
    private readonly IIdentityApi _identityApi;

    public PartnershipReviewService(
        IPartnershipApplicationRepository applicationRepository,
        IVenueRepository venueRepository,
        IUnitOfWork unitOfWork,
        IApplicationMailer applicationMailer,
        IIdentityApi identityApi)
    {
        _applicationRepository = applicationRepository;
        _venueRepository = venueRepository;
        _unitOfWork = unitOfWork;
        _applicationMailer = applicationMailer;
        _identityApi = identityApi;
    }

    /// <summary>
    /// The account lives in Identity, which shares no transaction with this module, so the order
    /// matters. A decided application is refused before an account exists. The account gets the
    /// ID of the application: when the save here fails, the administrator accepts again and
    /// Identity finds the same account instead of making a second one. The invitation goes last,
    /// so a link is never sent for a venue that was not saved.
    /// </summary>
    public async Task AcceptAsync(Guid applicationId, Guid administratorId, AcceptApplicationDto dto)
    {
        var application = await GetApplicationAsync(applicationId);
        application.Accept(administratorId, DateTime.UtcNow);

        var ownerId = application.Id;
        await _identityApi.CreateVenueAccountAsync(ownerId, dto.Username, application.Email);

        _venueRepository.Add(new Venue(application, ownerId));
        await _unitOfWork.SaveChangesAsync();

        await _identityApi.SendVenueInvitationAsync(ownerId);
    }

    public async Task RejectAsync(Guid applicationId, Guid administratorId, RejectApplicationDto dto)
    {
        var application = await GetApplicationAsync(applicationId);
        application.Reject(administratorId, dto.Reason, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        _applicationMailer.SendRejected(application);
    }

    /// <summary>Sends a new link when the earlier one has expired or was lost.</summary>
    public async Task ResendInvitationAsync(Guid applicationId)
    {
        var application = await GetApplicationAsync(applicationId);
        if (application.Status != ApplicationStatus.Accepted)
        {
            throw new DomainException("Only an accepted application has an invitation.");
        }

        await _identityApi.SendVenueInvitationAsync(application.Id);
    }

    private async Task<PartnershipApplication> GetApplicationAsync(Guid applicationId)
    {
        return await _applicationRepository.GetByIdAsync(applicationId)
            ?? throw new NotFoundException($"Application {applicationId} does not exist.");
    }
}
