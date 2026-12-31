using Hospitality.Application.VenueOverview;
using Hospitality.Application.Venues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Hospitality.Api;

[ApiController]
[Route("api/hospitality/venues")]
[Authorize(Roles = "venue")]
public sealed class VenueOverviewController : ControllerBase
{
    private readonly VenueOverviewQueries _overviewQueries;

    public VenueOverviewController(VenueOverviewQueries overviewQueries)
    {
        _overviewQueries = overviewQueries;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<VenueDto>> GetMine()
    {
        return await _overviewQueries.GetVenueOfOwnerAsync(User.GetUserId());
    }

    [HttpGet("mine/awards")]
    public async Task<ActionResult<List<VenueAwardDto>>> GetMyAwards()
    {
        return await _overviewQueries.GetAwardsOfOwnerAsync(User.GetUserId());
    }
}
