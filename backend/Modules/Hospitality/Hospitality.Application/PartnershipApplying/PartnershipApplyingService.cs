using Hospitality.Application.PartnershipApplications;
using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Identity.Contracts;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.PartnershipApplying;

public sealed class PartnershipApplyingService
{
    private readonly IPartnershipApplicationRepository _applicationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IApplicationMailer _applicationMailer;
    private readonly IIdentityApi _identityApi;
    private readonly INotificationsApi _notificationsApi;

    public PartnershipApplyingService(
        IPartnershipApplicationRepository applicationRepository,
        IUnitOfWork unitOfWork,
        IApplicationMailer applicationMailer,
        IIdentityApi identityApi,
        INotificationsApi notificationsApi)
    {
        _applicationRepository = applicationRepository;
        _unitOfWork = unitOfWork;
        _applicationMailer = applicationMailer;
        _identityApi = identityApi;
        _notificationsApi = notificationsApi;
    }

    public async Task SubmitAsync(SubmitApplicationDto dto)
    {
        if (dto.Latitude is null || dto.Longitude is null)
        {
            throw new DomainException("An application requires the location of the venue.");
        }

        var application = new PartnershipApplication(
            dto.VenueName, dto.VenueType, dto.Address, new GeoLocation(dto.Latitude.Value, dto.Longitude.Value),
            dto.ContactName, dto.Email, dto.Phone, dto.Message);
        if (await _applicationRepository.HasPendingAsync(application.Email))
        {
            throw new DomainException("An application with this email address is already waiting for a decision.");
        }

        _applicationRepository.Add(application);
        await _unitOfWork.SaveChangesAsync();

        // After the save, so a mail or notification that fails does not undo the application.
        _applicationMailer.SendReceived(application);
        await NotifyAdministratorsAsync(application);
    }

    private async Task NotifyAdministratorsAsync(PartnershipApplication application)
    {
        var administratorIds = await _identityApi.GetAdministratorIdsAsync();
        if (administratorIds.Count == 0)
        {
            return;
        }

        await _notificationsApi.SendAsync(new NotificationRequest(
            administratorIds, NotificationType.Partnership, "Nova prijava za saradnju",
            $"{application.VenueName} želi da sarađuje sa nama.",
            Link: $"/hospitality/admin/applications/{application.Id}"));
    }
}
