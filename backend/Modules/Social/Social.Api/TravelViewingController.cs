using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.TravelViewing;

namespace Social.Api;

[ApiController]
[Route("api/social/profiles")]
[Authorize]
public sealed class TravelViewingController : ControllerBase
{
    private readonly TravelViewingQueries _viewingQueries;

    public TravelViewingController(TravelViewingQueries viewingQueries)
    {
        _viewingQueries = viewingQueries;
    }

    // Always the caller's own statistics, because nobody else may see them (P1).
    [HttpGet("mine/travels")]
    public async Task<ActionResult<TravelStatisticsDto>> GetMyTravels()
    {
        return await _viewingQueries.GetMyTravelsAsync(User.GetUserId());
    }
}
