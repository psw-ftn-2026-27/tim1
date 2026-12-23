using Identity.Contracts;
using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.FollowRequests;
using Social.Domain.FollowRequests;

namespace Social.Application.FollowRequesting;

public sealed class FollowRequestingService
{
    private readonly IFollowRequestRepository _followRequestRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityApi _identityApi;
    private readonly INotificationsApi _notificationsApi;

    public FollowRequestingService(
        IFollowRequestRepository followRequestRepository,
        IUnitOfWork unitOfWork,
        IIdentityApi identityApi,
        INotificationsApi notificationsApi)
    {
        _followRequestRepository = followRequestRepository;
        _unitOfWork = unitOfWork;
        _identityApi = identityApi;
        _notificationsApi = notificationsApi;
    }

    public async Task SendFollowRequestAsync(Guid userId, Guid recipientId)
    {
        var existingRequests = await _followRequestRepository.GetBetweenAsync(userId, recipientId);

        var request = FollowRequestSending.Send(userId, recipientId, existingRequests);

        _followRequestRepository.Add(request);
        await _unitOfWork.SaveChangesAsync();

        // A request accepted at once (the recipient already follows the sender) needs no answer.
        if (request.Status == FollowRequestStatus.Pending)
        {
            await NotifyRecipientAsync(request);
        }
    }

    public async Task DeleteFollowRequestAsync(Guid userId, Guid requestId)
    {
        var request = await _followRequestRepository.GetByIdAsync(requestId);
        if (request is null)
        {
            throw new NotFoundException($"Follow request {requestId} does not exist.");
        }

        request.Delete(userId);

        _followRequestRepository.Remove(request);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AcceptFollowRequestAsync(Guid userId, Guid requestId)
    {
        var request = await GetRequestAsync(requestId);

        request.Accept(userId);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RejectFollowRequestAsync(Guid userId, Guid requestId)
    {
        var request = await GetRequestAsync(requestId);

        request.Reject(userId);

        await _unitOfWork.SaveChangesAsync();
    }

    // Sent after the save: the recipient answers with the buttons, which
    // FollowRequestActionHandler carries out.
    private async Task NotifyRecipientAsync(FollowRequest request)
    {
        var senders = await _identityApi.GetUsersAsync([request.SenderId]);
        var senderName = senders.FirstOrDefault()?.DisplayName ?? "Korisnik";

        await _notificationsApi.SendAsync(new NotificationRequest(
            [request.RecipientId],
            NotificationType.Follow,
            "Zahtev za praćenje",
            $"{senderName} želi da te prati.",
            Link: "/social/received-requests",
            ReferenceId: request.Id,
            Actions:
            [
                new NotificationActionRequest(FollowRequestActionHandler.AcceptKey, "Prihvati"),
                new NotificationActionRequest(FollowRequestActionHandler.RejectKey, "Odbij")
            ]));
    }

    private async Task<FollowRequest> GetRequestAsync(Guid requestId)
    {
        var request = await _followRequestRepository.GetByIdAsync(requestId);
        if (request is null)
        {
            throw new NotFoundException($"Follow request {requestId} does not exist.");
        }

        return request;
    }
}
