using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Notifications.Api;

/// <summary>
/// The live channel to the browser, mapped at /hubs/notifications. It only sends
/// (notificationReceived, unreadCountChanged) and offers clients nothing to call: every
/// user action goes through the REST endpoints. SignalR addresses a user by the
/// NameIdentifier claim, the same ID GetUserId reads.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
}
