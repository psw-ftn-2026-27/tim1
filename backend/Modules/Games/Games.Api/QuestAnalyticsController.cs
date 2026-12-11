using Games.Application.QuestAnalytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/quests")]
[Authorize(Roles = "explorer")]
public sealed class QuestAnalyticsController : ControllerBase
{
    private readonly QuestAnalyticsQueries _queries;

    public QuestAnalyticsController(QuestAnalyticsQueries queries)
    {
        _queries = queries;
    }

    [HttpGet("{questId:guid}/analytics")]
    public async Task<ActionResult<QuestAnalyticsDto>> GetAnalytics(Guid questId)
    {
        var analytics = await _queries.GetAnalyticsAsync(questId, User.GetUserId());
        if (analytics is null)
        {
            return Problem(statusCode: 409, title: "Analitika je dostupna tek nakon objavljivanja potrage.");
        }

        return Ok(analytics);
    }
}
