using Games.Application.GastroChallengeEntries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/gastro-challenges/{challengeId:guid}/entries")]
[Authorize(Roles = "venue")]
public sealed class GastroChallengeEntriesController : ControllerBase
{
    private readonly GastroChallengeEntriesService _service;
    private readonly GastroChallengeEntriesQueries _queries;

    public GastroChallengeEntriesController(
        GastroChallengeEntriesService service, GastroChallengeEntriesQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<MyEntryDto>> GetMine(Guid challengeId)
    {
        return await _queries.GetMyEntryAsync(User.GetUserId(), challengeId);
    }

    [HttpPost]
    public async Task<ActionResult> Enter(Guid challengeId, SaveEntryDto dto)
    {
        await _service.EnterAsync(User.GetUserId(), challengeId, dto);
        return NoContent();
    }

    [HttpPut("mine")]
    public async Task<ActionResult> ChangeMine(Guid challengeId, SaveEntryDto dto)
    {
        await _service.ChangeEntryAsync(User.GetUserId(), challengeId, dto);
        return NoContent();
    }

    [HttpDelete("mine")]
    public async Task<ActionResult> WithdrawMine(Guid challengeId)
    {
        await _service.WithdrawEntryAsync(User.GetUserId(), challengeId);
        return NoContent();
    }
}
