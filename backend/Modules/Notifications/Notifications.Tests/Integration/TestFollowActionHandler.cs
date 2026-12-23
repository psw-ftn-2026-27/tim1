using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Notifications.Tests.Integration;

public sealed record HandledAction(Guid UserId, string ActionKey, Guid ReferenceId);

/// <summary>What the test handler was asked to carry out, so a test can see that it was called.</summary>
public sealed class HandledActionLog
{
    public List<HandledAction> Actions { get; } = [];
}

/// <summary>
/// Stands in for the module that owns Follow notifications. It refuses the action on
/// <see cref="RefusedReferenceId"/>, the way a module refuses a request that no longer exists.
/// </summary>
public sealed class TestFollowActionHandler : INotificationActionHandler
{
    public static readonly Guid RefusedReferenceId = Guid.Parse("40000000-0000-0000-0000-000000000099");

    private readonly HandledActionLog _log;

    public TestFollowActionHandler(HandledActionLog log)
    {
        _log = log;
    }

    public NotificationType Type => NotificationType.Follow;

    public Task HandleAsync(Guid userId, string actionKey, Guid referenceId)
    {
        if (referenceId == RefusedReferenceId)
        {
            throw new DomainException("The follow request was withdrawn.");
        }

        _log.Actions.Add(new HandledAction(userId, actionKey, referenceId));
        return Task.CompletedTask;
    }
}
