using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.NotificationInbox;
using Notifications.Application.Notifications;
using Shared.Api;
using Shared.Domain;

namespace Notifications.Api;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationInboxController : ControllerBase
{
    private readonly NotificationInboxService _inboxService;
    private readonly NotificationInboxQueries _inboxQueries;

    public NotificationInboxController(NotificationInboxService inboxService, NotificationInboxQueries inboxQueries)
    {
        _inboxService = inboxService;
        _inboxQueries = inboxQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<NotificationDto>>> GetNotifications(
        [FromQuery] bool unreadOnly = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        return await _inboxQueries.GetNotificationsAsync(User.GetUserId(), unreadOnly, page, pageSize);
    }

    [HttpGet("unread-summary")]
    public async Task<ActionResult<UnreadSummaryDto>> GetUnreadSummary()
    {
        return await _inboxQueries.GetUnreadSummaryAsync(User.GetUserId());
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult> MarkAsRead(Guid id)
    {
        await _inboxService.MarkAsReadAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<ActionResult> MarkAllAsRead()
    {
        await _inboxService.MarkAllAsReadAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/actions/{key}")]
    public async Task<ActionResult> ResolveAction(Guid id, string key)
    {
        await _inboxService.ResolveActionAsync(User.GetUserId(), id, key);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _inboxService.DeleteAsync(User.GetUserId(), id);
        return NoContent();
    }
}
