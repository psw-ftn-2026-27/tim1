using Hospitality.Application.VenueCapacityEditing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Hospitality.Api;

[ApiController]
[Route("api/hospitality/venues")]
[Authorize(Roles = "venue")]
public sealed class VenueCapacityEditingController : ControllerBase
{
    private readonly VenueCapacityEditingService _capacityEditingService;

    public VenueCapacityEditingController(VenueCapacityEditingService capacityEditingService)
    {
        _capacityEditingService = capacityEditingService;
    }

    [HttpPut("mine/capacity")]
    public async Task<ActionResult> ChangeHourlyCapacity(ChangeHourlyCapacityDto dto)
    {
        await _capacityEditingService.ChangeHourlyCapacityAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
