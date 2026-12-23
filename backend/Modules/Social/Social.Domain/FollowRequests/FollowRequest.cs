using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.FollowRequests;

public sealed class FollowRequest : AggregateRoot
{
    public Guid SenderId { get; private set; }
    public Guid RecipientId { get; private set; }
    public FollowRequestStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private FollowRequest() { }

    public FollowRequest(Guid senderId, Guid recipientId)
        : base(Guid.NewGuid())
    {
        if (senderId == recipientId)
        {
            throw new DomainException("A user cannot send a follow request to themselves.");
        }

        SenderId = senderId;
        RecipientId = recipientId;
        Status = FollowRequestStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public void Accept(Guid userId)
    {
        EnsureRecipient(userId, "accepted");
        EnsurePending("accepted");

        Status = FollowRequestStatus.Accepted;
    }

    public void Reject(Guid userId)
    {
        EnsureRecipient(userId, "rejected");
        EnsurePending("rejected");

        Status = FollowRequestStatus.Rejected;
    }

    public void Delete(Guid userId)
    {
        if (SenderId != userId)
        {
            throw new DomainException("Only the sender can delete a follow request.");
        }

        EnsurePending("deleted");
    }

    public void RemoveFollower(Guid userId)
    {
        EnsureRecipient(userId, "removed as a follower");
        EnsureAccepted("removed as a follower");
    }

    public void StopFollowing(Guid userId)
    {
        if (SenderId != userId)
        {
            throw new DomainException("Only the sender can stop following through a follow request.");
        }

        EnsureAccepted("stopped");
    }

    private void EnsureAccepted(string action)
    {
        if (Status != FollowRequestStatus.Accepted)
        {
            throw new DomainException($"Only an accepted follow request can be {action}.");
        }
    }

    private void EnsureRecipient(Guid userId, string action)
    {
        if (RecipientId != userId)
        {
            throw new DomainException($"Only the recipient can have a follow request {action}.");
        }
    }

    // Still waiting for the recipient's answer; a notification action uses it as a guard.
    public bool IsPending()
    {
        return Status == FollowRequestStatus.Pending;
    }

    private void EnsurePending(string action)
    {
        if (!IsPending())
        {
            throw new DomainException($"Only a pending follow request can be {action}.");
        }
    }
}
