using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Application.ClubRoles;

public sealed class ClubRolesService
{
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public ClubRolesService(IClubRepository clubRepository, IUnitOfWork unitOfWork, INotificationsApi notificationsApi)
    {
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task PromoteToModeratorAsync(Guid clubId, Guid ownerId, Guid memberId)
    {
        var club = await GetClubAsync(clubId);

        club.PromoteToModerator(ownerId, memberId);
        await _unitOfWork.SaveChangesAsync();

        await NotifyMemberAsync(memberId, "Postao si moderator",
            $"Vlasnik kluba „{club.Name}“ te je unapredio u moderatora.", $"/social/clubs/{club.Id}");
    }

    public async Task TransferOwnershipAsync(Guid clubId, Guid ownerId, Guid memberId)
    {
        var club = await GetClubAsync(clubId);

        club.TransferOwnership(ownerId, memberId);
        await _unitOfWork.SaveChangesAsync();

        await NotifyMemberAsync(memberId, "Postao si vlasnik kluba",
            $"Preneto ti je vlasništvo kluba „{club.Name}“.", $"/social/clubs/{club.Id}");
    }

    public async Task RemoveMemberAsync(Guid clubId, Guid removerId, Guid memberId)
    {
        var club = await GetClubAsync(clubId);

        club.RemoveMember(removerId, memberId);
        await _unitOfWork.SaveChangesAsync();

        await NotifyMemberAsync(memberId, "Uklonjen si iz kluba",
            $"Više nisi član kluba „{club.Name}“.", "/social/clubs");
    }

    private Task NotifyMemberAsync(Guid memberId, string title, string text, string link)
    {
        return _notificationsApi.SendAsync(new NotificationRequest(
            [memberId], NotificationType.Club, title, text, Link: link));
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
