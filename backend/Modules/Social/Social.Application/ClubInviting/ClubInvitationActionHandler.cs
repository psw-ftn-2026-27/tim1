using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Social.Application.ClubInviting;

/// <summary>
/// Carries out the buttons of a club invitation notification. Notifications calls it when the
/// invited user clicks "Prihvati" or "Odbij"; the reference ID is the club.
/// </summary>
public sealed class ClubInvitationActionHandler : INotificationActionHandler
{
    public const string AcceptKey = "accept";
    public const string DeclineKey = "decline";

    private readonly ClubInvitingService _clubInvitingService;

    public ClubInvitationActionHandler(ClubInvitingService clubInvitingService)
    {
        _clubInvitingService = clubInvitingService;
    }

    public NotificationType Type => NotificationType.Club;

    public Task HandleAsync(Guid userId, string actionKey, Guid referenceId)
    {
        return actionKey switch
        {
            AcceptKey => _clubInvitingService.AcceptInvitationAsync(referenceId, userId),
            DeclineKey => _clubInvitingService.DeclineInvitationAsync(referenceId, userId),
            _ => throw new DomainException($"A club invitation has no action {actionKey}."),
        };
    }
}
