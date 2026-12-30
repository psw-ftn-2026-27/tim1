using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PremiumSubscriptions;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/premium-subscription")]
[Authorize(Roles = "venue")]
public sealed class PremiumSubscriptionsController : ControllerBase
{
    private readonly PremiumSubscriptionsService _premiumSubscriptionsService;
    private readonly PremiumSubscriptionsQueries _premiumSubscriptionsQueries;

    public PremiumSubscriptionsController(
        PremiumSubscriptionsService premiumSubscriptionsService,
        PremiumSubscriptionsQueries premiumSubscriptionsQueries)
    {
        _premiumSubscriptionsService = premiumSubscriptionsService;
        _premiumSubscriptionsQueries = premiumSubscriptionsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PremiumSubscriptionDto>> GetSubscription()
    {
        return await _premiumSubscriptionsQueries.GetSubscriptionAsync(User.GetUserId());
    }

    [HttpPost("trial")]
    public async Task<ActionResult> StartTrial()
    {
        await _premiumSubscriptionsService.StartTrialAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPost("paid-months")]
    public async Task<ActionResult> PayMonth()
    {
        await _premiumSubscriptionsService.PayMonthAsync(User.GetUserId());
        return NoContent();
    }
}
