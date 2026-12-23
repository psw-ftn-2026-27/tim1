using Games.Application.QuestManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/quests")]
[Authorize(Roles = "explorer")]
public sealed class QuestManagementController : ControllerBase
{
    private readonly QuestManagementService _service;
    private readonly QuestManagementQueries _queries;

    public QuestManagementController(QuestManagementService service, QuestManagementQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<QuestSummaryDto>>> GetMine()
    {
        return Ok(await _queries.GetMyQuestsAsync(User.GetUserId()));
    }

    [HttpGet("{questId:guid}")]
    public async Task<ActionResult<QuestDetailDto>> GetById(Guid questId)
    {
        return await _queries.GetByIdAsync(questId, User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(SaveQuestDto dto)
    {
        return await _service.CreateAsync(User.GetUserId(), dto);
    }

    [HttpPut("{questId:guid}")]
    public async Task<ActionResult> Update(Guid questId, SaveQuestDto dto)
    {
        await _service.UpdateAsync(questId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{questId:guid}/starting-quiz")]
    public async Task<ActionResult> SaveStartingQuiz(Guid questId, SaveStartingQuizDto dto)
    {
        await _service.SaveStartingQuizAsync(questId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{questId:guid}/steps")]
    public async Task<ActionResult<Guid>> AddLocationStep(Guid questId, SaveQuestLocationStepDto dto)
    {
        return await _service.AddLocationStepAsync(questId, User.GetUserId(), dto);
    }

    [HttpPut("{questId:guid}/steps/{stepId:guid}")]
    public async Task<ActionResult> UpdateLocationStep(Guid questId, Guid stepId, SaveQuestLocationStepDto dto)
    {
        await _service.UpdateLocationStepAsync(questId, stepId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{questId:guid}/steps/{stepId:guid}")]
    public async Task<ActionResult> RemoveLocationStep(Guid questId, Guid stepId)
    {
        await _service.RemoveLocationStepAsync(questId, stepId, User.GetUserId());
        return NoContent();
    }

    [HttpPut("{questId:guid}/steps/order")]
    public async Task<ActionResult> ReorderSteps(Guid questId, ReorderQuestStepsDto dto)
    {
        await _service.ReorderStepsAsync(questId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{questId:guid}/submit")]
    public async Task<ActionResult> SubmitForReview(Guid questId)
    {
        await _service.SubmitForReviewAsync(questId, User.GetUserId());
        return NoContent();
    }
}
