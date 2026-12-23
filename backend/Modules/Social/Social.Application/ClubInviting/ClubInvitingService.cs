using Identity.Contracts;
using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Application.ClubInviting;

public sealed class ClubInvitingService
{
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityApi _identityApi;
    private readonly INotificationsApi _notificationsApi;

    public ClubInvitingService(
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork,
        IIdentityApi identityApi,
        INotificationsApi notificationsApi)
    {
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
        _identityApi = identityApi;
        _notificationsApi = notificationsApi;
    }

    public async Task InviteMemberAsync(Guid clubId, Guid inviterId, Guid userId)
    {
        var club = await GetClubAsync(clubId);

        club.InviteMember(inviterId, userId);
        await _unitOfWork.SaveChangesAsync();

        // The invited user answers with the buttons, which ClubInvitationActionHandler carries out.
        var inviters = await _identityApi.GetUsersAsync([inviterId]);
        var inviterName = inviters.FirstOrDefault()?.DisplayName ?? "Korisnik";
        await _notificationsApi.SendAsync(new NotificationRequest(
            [userId],
            NotificationType.Club,
            "Poziv u klub",
            $"{inviterName} te poziva u klub „{club.Name}“.",
            Link: "/social/invitations",
            ReferenceId: club.Id,
            Actions:
            [
                new NotificationActionRequest(ClubInvitationActionHandler.AcceptKey, "Prihvati"),
                new NotificationActionRequest(ClubInvitationActionHandler.DeclineKey, "Odbij")
            ]));
    }

    public async Task AcceptInvitationAsync(Guid clubId, Guid userId)
    {
        var club = await GetClubAsync(clubId);

        club.AcceptInvitation(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeclineInvitationAsync(Guid clubId, Guid userId)
    {
        var club = await GetClubAsync(clubId);

        club.DeclineInvitation(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Club> GetClubAsync(Guid clubId)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }
}
