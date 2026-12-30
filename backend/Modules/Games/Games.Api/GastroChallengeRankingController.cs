using Games.Application.GastroChallengeRanking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/gastro-challenges/{challengeId:guid}")]
[Authorize(Roles = "administrator,explorer,venue")]
public sealed class GastroChallengeRankingController : ControllerBase
{
    private readonly GastroChallengeRankingQueries _queries;

    public GastroChallengeRankingController(GastroChallengeRankingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet("ranking")]
    public async Task<ActionResult<GastroChallengeRankingDto>> GetRanking(Guid challengeId)
    {
        return await _queries.GetRankingAsync(challengeId);
    }

    [HttpGet("entries/{entryId:guid}/duels")]
    public async Task<ActionResult<IReadOnlyList<DuelDto>>> GetDuels(Guid challengeId, Guid entryId)
    {
        return Ok(await _queries.GetDuelsAsync(challengeId, entryId));
    }
}
