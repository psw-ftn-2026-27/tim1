using Games.Application.PlaceInterest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/food-places")]
[Authorize(Roles = "administrator")]
public sealed class PlaceInterestController : ControllerBase
{
    private readonly PlaceInterestQueries _interestQueries;

    public PlaceInterestController(PlaceInterestQueries interestQueries)
    {
        _interestQueries = interestQueries;
    }

    [HttpGet("interest")]
    public async Task<ActionResult<IReadOnlyList<PlaceInterestDto>>> GetForMonth(
        [FromQuery] int year, [FromQuery] int month)
    {
        return Ok(await _interestQueries.GetForMonthAsync(year, month));
    }
}
