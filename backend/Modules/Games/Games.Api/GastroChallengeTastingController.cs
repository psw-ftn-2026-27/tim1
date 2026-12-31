using Games.Application.GastroChallengeTasting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/gastro-challenges/{challengeId:guid}")]
[Authorize(Roles = "explorer")]
public sealed class GastroChallengeTastingController : ControllerBase
{
    private readonly GastroChallengeTastingService _service;
    private readonly GastroChallengeTastingQueries _queries;

    public GastroChallengeTastingController(
        GastroChallengeTastingService service, GastroChallengeTastingQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("tastings/mine")]
    public async Task<ActionResult<MyTastingsDto>> GetMine(Guid challengeId)
    {
        return await _queries.GetMyTastingsAsync(User.GetUserId(), challengeId);
    }

    // The first tasting leads to no comparison, so its response is empty (204).
    [HttpPost("tastings")]
    public async Task<ActionResult<Guid?>> Record(Guid challengeId, RecordTastingDto dto)
    {
        return await _service.RecordTastingAsync(User.GetUserId(), challengeId, dto);
    }

    [HttpGet("comparisons/pending")]
    public async Task<ActionResult<PendingComparisonDto>> GetPendingComparison(Guid challengeId)
    {
        return await _queries.GetPendingComparisonAsync(User.GetUserId(), challengeId);
    }

    [HttpPost("comparisons/pending/choice")]
    public async Task<ActionResult> ChooseBetterDish(Guid challengeId, ChooseBetterDishDto dto)
    {
        await _service.ChooseBetterDishAsync(User.GetUserId(), challengeId, dto);
        return NoContent();
    }
}
