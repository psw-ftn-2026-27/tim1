using Identity.Contracts;
using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Application.ClubMembership;

public sealed class ClubMembershipService
{
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityApi _identityApi;
    private readonly INotificationsApi _notificationsApi;

    public ClubMembershipService(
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

    public async Task RequestMembershipAsync(Guid clubId, Guid userId)
    {
        var club = await GetClubAsync(clubId);

        club.RequestMembership(userId);
        await _unitOfWork.SaveChangesAsync();

        // Requests to the same club merge into one notification while the owner has not read it.
        var requesters = await _identityApi.GetUsersAsync([userId]);
        var requesterName = requesters.FirstOrDefault()?.DisplayName ?? "Korisnik";
        await _notificationsApi.SendAsync(new NotificationRequest(
            [club.OwnerId],
            NotificationType.Club,
            "Zahtev za članstvo",
            $"{requesterName} želi da se učlani u klub „{club.Name}“.",
            Link: $"/social/clubs/{club.Id}/requests",
            GroupKey: $"club-membership-requests:{club.Id}"));
    }

    public async Task WithdrawMembershipRequestAsync(Guid clubId, Guid userId)
    {
        var club = await GetClubAsync(clubId);

        club.WithdrawMembershipRequest(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AcceptMembershipRequestAsync(Guid clubId, Guid resolverId, Guid requesterId)
    {
        var club = await GetClubAsync(clubId);

        club.AcceptMembershipRequest(resolverId, requesterId);
        await _unitOfWork.SaveChangesAsync();

        await NotifyRequesterAsync(club, requesterId, "Zahtev za članstvo prihvaćen",
            $"Sada si član kluba „{club.Name}“.");
    }

    public async Task RejectMembershipRequestAsync(Guid clubId, Guid resolverId, Guid requesterId)
    {
        var club = await GetClubAsync(clubId);

        club.RejectMembershipRequest(resolverId, requesterId);
        await _unitOfWork.SaveChangesAsync();

        await NotifyRequesterAsync(club, requesterId, "Zahtev za članstvo odbijen",
            $"Tvoj zahtev za članstvo u klubu „{club.Name}“ je odbijen.");
    }

    private Task NotifyRequesterAsync(Club club, Guid requesterId, string title, string text)
    {
        return _notificationsApi.SendAsync(new NotificationRequest(
            [requesterId], NotificationType.Club, title, text, Link: $"/social/clubs/{club.Id}"));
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
