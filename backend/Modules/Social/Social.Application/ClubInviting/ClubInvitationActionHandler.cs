using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;

namespace Social.Application.ClubInviting;

/// <summary>
/// Carries out the buttons of a club invitation notification. Notifications calls it when the
/// invited user clicks "Prihvati" or "Odbij"; the reference ID is the club.
/// An invitation already accepted or declined on the Social pages counts as done, so the
/// notification is resolved instead of failing with an error.
/// </summary>
public sealed class ClubInvitationActionHandler : INotificationActionHandler
{
    public const string AcceptKey = "accept";
    public const string DeclineKey = "decline";

    private readonly IClubRepository _clubRepository;
    private readonly ClubInvitingService _clubInvitingService;

    public ClubInvitationActionHandler(IClubRepository clubRepository, ClubInvitingService clubInvitingService)
    {
        _clubRepository = clubRepository;
        _clubInvitingService = clubInvitingService;
    }

    public NotificationType Type => NotificationType.Club;

    public async Task HandleAsync(Guid userId, string actionKey, Guid referenceId)
    {
        var club = await _clubRepository.GetByIdAsync(referenceId);
        if (club is null || !club.HasPendingInvitation(userId))
        {
            return;
        }

        await (actionKey switch
        {
            AcceptKey => _clubInvitingService.AcceptInvitationAsync(referenceId, userId),
            DeclineKey => _clubInvitingService.DeclineInvitationAsync(referenceId, userId),
            _ => throw new DomainException($"A club invitation has no action {actionKey}."),
        });
    }
}
