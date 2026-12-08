using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.FollowRequests;

namespace Social.Application.FollowRequesting;

/// <summary>
/// Carries out the buttons of a follow request notification. Notifications calls it when the
/// recipient clicks "Prihvati" or "Odbij"; the reference ID is the follow request.
/// A request already answered or withdrawn on the Social pages counts as done, so the
/// notification is resolved instead of failing with an error.
/// </summary>
public sealed class FollowRequestActionHandler : INotificationActionHandler
{
    public const string AcceptKey = "accept";
    public const string RejectKey = "reject";

    private readonly IFollowRequestRepository _followRequestRepository;
    private readonly FollowRequestingService _followRequestingService;

    public FollowRequestActionHandler(
        IFollowRequestRepository followRequestRepository,
        FollowRequestingService followRequestingService)
    {
        _followRequestRepository = followRequestRepository;
        _followRequestingService = followRequestingService;
    }

    public NotificationType Type => NotificationType.Follow;

    public async Task HandleAsync(Guid userId, string actionKey, Guid referenceId)
    {
        var request = await _followRequestRepository.GetByIdAsync(referenceId);
        if (request is null || !request.IsPending())
        {
            return;
        }

        await (actionKey switch
        {
            AcceptKey => _followRequestingService.AcceptFollowRequestAsync(userId, referenceId),
            RejectKey => _followRequestingService.RejectFollowRequestAsync(userId, referenceId),
            _ => throw new DomainException($"A follow request has no action {actionKey}."),
        });
    }
}
