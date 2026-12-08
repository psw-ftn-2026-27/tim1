using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.NotificationPreferences;
using Shared.Api;

namespace Notifications.Api;

[ApiController]
[Route("api/notifications/preferences")]
[Authorize]
public sealed class NotificationPreferencesController : ControllerBase
{
    private readonly NotificationPreferencesService _preferencesService;
    private readonly NotificationPreferencesQueries _preferencesQueries;

    public NotificationPreferencesController(
        NotificationPreferencesService preferencesService,
        NotificationPreferencesQueries preferencesQueries)
    {
        _preferencesService = preferencesService;
        _preferencesQueries = preferencesQueries;
    }

    [HttpGet]
    public async Task<ActionResult<List<NotificationTypePreferenceDto>>> GetPreferences()
    {
        return await _preferencesQueries.GetPreferencesAsync(User.GetUserId());
    }

    [HttpPut]
    public async Task<ActionResult> SetTypeEnabled(SetTypeEnabledDto dto)
    {
        await _preferencesService.SetTypeEnabledAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
