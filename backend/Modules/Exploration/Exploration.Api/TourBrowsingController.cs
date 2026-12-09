using Exploration.Application.TourBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize]
public sealed class TourBrowsingController : ControllerBase
{
    private readonly TourBrowsingService _browsingService;
    private readonly TourBrowsingQueries _browsingQueries;

    public TourBrowsingController(TourBrowsingService browsingService, TourBrowsingQueries browsingQueries)
    {
        _browsingService = browsingService;
        _browsingQueries = browsingQueries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<PageResult<PricedTourDto>>> GetPublished([FromQuery] TourSearchDto search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _browsingQueries.GetPublishedAsync(search, page, pageSize);
    }

    [HttpPost("location-searches")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> RecordLocationSearch(TourSearchDto search)
    {
        await _browsingService.RecordLocationSearchAsync(User.GetUserId(), search);
        return NoContent();
    }
}
