using Games.Application.QuestPlaying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/quests/play")]
[Authorize(Roles = "explorer")]
public sealed class QuestPlayingController : ControllerBase
{
    private readonly QuestPlayingService _service;
    private readonly QuestPlayingQueries _queries;

    public QuestPlayingController(QuestPlayingService service, QuestPlayingQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PublishedQuestDto>>> GetPublished(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetPublishedAsync(page, pageSize);
    }

    [HttpGet("{questId:guid}")]
    public async Task<ActionResult<QuestPlayStateDto>> GetPlayState(Guid questId)
    {
        return await _queries.GetPlayStateAsync(questId, User.GetUserId());
    }

    [HttpPost("{questId:guid}/start")]
    public async Task<ActionResult<Guid>> Start(Guid questId)
    {
        return await _service.StartAsync(questId, User.GetUserId());
    }

    [HttpPost("attempts/{attemptId:guid}/answer")]
    public async Task<ActionResult> SubmitQuizAnswer(Guid attemptId, SubmitQuestQuizAnswerDto dto)
    {
        await _service.SubmitQuizAnswerAsync(attemptId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("attempts/{attemptId:guid}/confirm-location")]
    public async Task<ActionResult> ConfirmLocation(Guid attemptId, ConfirmQuestLocationDto dto)
    {
        await _service.ConfirmLocationAsync(attemptId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("attempts/{attemptId:guid}/abandon")]
    public async Task<ActionResult> Abandon(Guid attemptId)
    {
        await _service.AbandonAsync(attemptId, User.GetUserId());
        return NoContent();
    }

    [HttpGet("attempts/{attemptId:guid}/steps/{stepId:guid}/photos/{photoId:guid}")]
    public async Task<ActionResult> GetStepPhoto(Guid attemptId, Guid stepId, Guid photoId)
    {
        var photo = await _queries.GetStepPhotoAsync(attemptId, stepId, photoId, User.GetUserId());
        return File(photo.Content, photo.ContentType);
    }
}
