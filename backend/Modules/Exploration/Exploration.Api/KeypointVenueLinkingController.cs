using Exploration.Application.KeypointVenueLinking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class KeypointVenueLinkingController : ControllerBase
{
    private readonly KeypointVenueLinkingService _linkingService;
    private readonly KeypointVenueLinkingQueries _linkingQueries;

    public KeypointVenueLinkingController(
        KeypointVenueLinkingService linkingService,
        KeypointVenueLinkingQueries linkingQueries)
    {
        _linkingService = linkingService;
        _linkingQueries = linkingQueries;
    }

    [HttpGet("{id:guid}/premium-venues")]
    public async Task<ActionResult<List<PremiumVenueDto>>> GetPremiumVenues(Guid id)
    {
        return await _linkingQueries.GetPremiumVenuesAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/keypoints/{keypointId:guid}/venue")]
    public async Task<ActionResult<LinkedVenueDto?>> GetLinkedVenue(Guid id, Guid keypointId)
    {
        return await _linkingQueries.GetLinkedVenueAsync(id, User.GetUserId(), keypointId);
    }

    [HttpPut("{id:guid}/keypoints/{keypointId:guid}/venue")]
    public async Task<ActionResult> LinkKeypointToVenue(Guid id, Guid keypointId, LinkKeypointToVenueDto dto)
    {
        await _linkingService.LinkKeypointToVenueAsync(id, User.GetUserId(), keypointId, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/keypoints/{keypointId:guid}/venue")]
    public async Task<ActionResult> UnlinkKeypointFromVenue(Guid id, Guid keypointId)
    {
        await _linkingService.UnlinkKeypointFromVenueAsync(id, User.GetUserId(), keypointId);
        return NoContent();
    }
}
