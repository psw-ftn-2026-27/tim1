using Games.Application.TourRewards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/tour-rewards")]
[Authorize(Roles = "explorer")]
public sealed class TourRewardsController : ControllerBase
{
    private readonly TourRewardsService _service;
    private readonly TourRewardsQueries _queries;

    public TourRewardsController(TourRewardsService service, TourRewardsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("{sessionId:guid}")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<TourRewardStatusDto>> GetStatus(Guid sessionId)
    {
        return await _queries.GetStatusAsync(User.GetUserId(), sessionId);
    }

    [HttpPost("{sessionId:guid}/claim")]
    public async Task<ActionResult<TourRewardDto>> Claim(Guid sessionId)
    {
        return await _service.ClaimAsync(User.GetUserId(), sessionId);
    }
}
