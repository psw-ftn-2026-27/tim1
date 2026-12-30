using Exploration.Application.KeypointAvailabilityEditing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class KeypointAvailabilityEditingController : ControllerBase
{
    private readonly KeypointAvailabilityEditingService _availabilityService;
    private readonly KeypointAvailabilityEditingQueries _availabilityQueries;

    public KeypointAvailabilityEditingController(
        KeypointAvailabilityEditingService availabilityService,
        KeypointAvailabilityEditingQueries availabilityQueries)
    {
        _availabilityService = availabilityService;
        _availabilityQueries = availabilityQueries;
    }

    [HttpGet("{id:guid}/availability")]
    public async Task<ActionResult<List<KeypointAvailabilityDto>>> GetTourAvailability(Guid id)
    {
        return await _availabilityQueries.GetTourAvailabilityAsync(id, User.GetUserId());
    }

    [HttpPut("{id:guid}/keypoints/{keypointId:guid}/availability")]
    public async Task<ActionResult> SetKeypointAvailability(Guid id, Guid keypointId, AvailabilityDto dto)
    {
        await _availabilityService.SetAsync(id, User.GetUserId(), keypointId, dto);
        return NoContent();
    }
}
