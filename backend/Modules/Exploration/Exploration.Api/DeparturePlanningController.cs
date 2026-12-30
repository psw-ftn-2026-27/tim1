using Exploration.Application.DeparturePlanning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize]
public sealed class DeparturePlanningController : ControllerBase
{
    private readonly DeparturePlanningQueries _planningQueries;

    public DeparturePlanningController(DeparturePlanningQueries planningQueries)
    {
        _planningQueries = planningQueries;
    }

    [HttpGet("{id:guid}/departure-plan")]
    public async Task<ActionResult<DeparturePlanDto>> GetPlan(Guid id, [FromQuery] DeparturePlanRequestDto request)
    {
        return await _planningQueries.GetPlanAsync(User.GetUserId(), id, request);
    }
}
