using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Social.Application.FollowRequesting;

/// <summary>
/// Carries out the buttons of a follow request notification. Notifications calls it when the
/// recipient clicks "Prihvati" or "Odbij"; the reference ID is the follow request.
/// </summary>
public sealed class FollowRequestActionHandler : INotificationActionHandler
{
    public const string AcceptKey = "accept";
    public const string RejectKey = "reject";

    private readonly FollowRequestingService _followRequestingService;

    public FollowRequestActionHandler(FollowRequestingService followRequestingService)
    {
        _followRequestingService = followRequestingService;
    }

    public NotificationType Type => NotificationType.Follow;

    public Task HandleAsync(Guid userId, string actionKey, Guid referenceId)
    {
        return actionKey switch
        {
            AcceptKey => _followRequestingService.AcceptFollowRequestAsync(userId, referenceId),
            RejectKey => _followRequestingService.RejectFollowRequestAsync(userId, referenceId),
            _ => throw new DomainException($"A follow request has no action {actionKey}."),
        };
    }
}
