using Games.Application.ChallengeExploration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/exploration")]
[Authorize(Roles = "explorer")]
public sealed class ChallengeExplorationController : ControllerBase
{
    private readonly ChallengeExplorationService _explorationService;
    private readonly ChallengeExplorationQueries _explorationQueries;

    public ChallengeExplorationController(
        ChallengeExplorationService explorationService,
        ChallengeExplorationQueries explorationQueries)
    {
        _explorationService = explorationService;
        _explorationQueries = explorationQueries;
    }

    [HttpGet("map")]
    public async Task<ActionResult<ExplorationMapDto>> GetMap()
    {
        return await _explorationQueries.GetMapAsync(User.GetUserId());
    }

    [HttpPut("position")]
    public async Task<ActionResult> SavePosition(SaveExplorationPositionDto dto)
    {
        await _explorationService.SavePositionAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpGet("areas")]
    public async Task<ActionResult<IReadOnlyList<AreaProgressDto>>> GetAreas()
    {
        return Ok(await _explorationQueries.GetAreasAsync(User.GetUserId()));
    }

    [HttpGet("areas/{id:guid}/leaderboard")]
    public async Task<ActionResult<AreaLeaderboardDto>> GetLeaderboard(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _explorationQueries.GetLeaderboardAsync(id, User.GetUserId(), page, pageSize);
    }
}
