using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.DemandAnalytics;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/analytics")]
[Authorize(Roles = "explorer")]
public sealed class DemandAnalyticsController : ControllerBase
{
    private readonly DemandAnalyticsQueries _demandAnalyticsQueries;

    public DemandAnalyticsController(DemandAnalyticsQueries demandAnalyticsQueries)
    {
        _demandAnalyticsQueries = demandAnalyticsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<List<TourDemandDto>>> GetTourDemands()
    {
        return await _demandAnalyticsQueries.GetTourDemandsAsync(User.GetUserId());
    }

    [HttpGet("{tourId:guid}")]
    public async Task<ActionResult<TourDemandDetailsDto>> GetTourDemandDetails(Guid tourId)
    {
        return await _demandAnalyticsQueries.GetTourDemandDetailsAsync(User.GetUserId(), tourId);
    }
}
