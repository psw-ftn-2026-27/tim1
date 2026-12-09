using Exploration.Application.TourStatistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-statistics")]
[Authorize(Roles = "explorer")]
public sealed class TourStatisticsController : ControllerBase
{
    private readonly TourStatisticsQueries _statisticsQueries;

    public TourStatisticsController(TourStatisticsQueries statisticsQueries)
    {
        _statisticsQueries = statisticsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<TourStatisticsOverviewDto>> GetMyOverview()
    {
        return await _statisticsQueries.GetMyOverviewAsync(User.GetUserId());
    }

    [HttpGet("{tourId:guid}")]
    public async Task<ActionResult<TourStatisticsDto>> GetTourStatistics(Guid tourId)
    {
        return await _statisticsQueries.GetTourStatisticsAsync(User.GetUserId(), tourId);
    }
}
