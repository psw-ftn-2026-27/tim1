using Games.Application.GastroChallengeBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/gastro-challenges")]
[Authorize(Roles = "administrator,explorer,venue")]
public sealed class GastroChallengeBrowsingController : ControllerBase
{
    private readonly GastroChallengeBrowsingQueries _queries;

    public GastroChallengeBrowsingController(GastroChallengeBrowsingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OngoingGastroChallengeDto>>> GetOngoing()
    {
        return Ok(await _queries.GetOngoingAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GastroChallengeDto>> GetById(Guid id)
    {
        return await _queries.GetByIdAsync(id);
    }
}
