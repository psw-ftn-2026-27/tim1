using Games.Application.QuestReview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/quests/review")]
[Authorize(Roles = "administrator")]
public sealed class QuestReviewController : ControllerBase
{
    private readonly QuestReviewService _service;
    private readonly QuestReviewQueries _queries;

    public QuestReviewController(QuestReviewService service, QuestReviewQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<QuestReviewSummaryDto>>> GetPending(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetPendingAsync(page, pageSize);
    }

    [HttpGet("{questId:guid}")]
    public async Task<ActionResult<QuestReviewDetailDto>> GetById(Guid questId)
    {
        return await _queries.GetByIdAsync(questId);
    }

    [HttpGet("{questId:guid}/photos/{photoId:guid}")]
    public async Task<ActionResult> GetPhoto(Guid questId, Guid photoId)
    {
        var photo = await _queries.GetPhotoAsync(questId, photoId);
        return File(photo.Content, photo.ContentType);
    }

    [HttpPost("{questId:guid}/publish")]
    public async Task<ActionResult> Publish(Guid questId)
    {
        await _service.PublishAsync(questId);
        return NoContent();
    }

    [HttpPost("{questId:guid}/return")]
    public async Task<ActionResult> ReturnForRevision(Guid questId, ReturnQuestForRevisionDto dto)
    {
        await _service.ReturnForRevisionAsync(questId, dto);
        return NoContent();
    }
}
