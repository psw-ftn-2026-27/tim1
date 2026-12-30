using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.ScratchCards;
using Shared.Api;

namespace Payment.Api;

// Only explorers scratch, because only they can spend the coupon at checkout.
[ApiController]
[Route("api/payment/scratch-cards")]
[Authorize(Roles = "explorer")]
public sealed class ScratchCardsController : ControllerBase
{
    private readonly ScratchCardsService _scratchCardsService;
    private readonly ScratchCardsQueries _scratchCardsQueries;

    public ScratchCardsController(ScratchCardsService scratchCardsService, ScratchCardsQueries scratchCardsQueries)
    {
        _scratchCardsService = scratchCardsService;
        _scratchCardsQueries = scratchCardsQueries;
    }

    [HttpGet("today")]
    public async Task<ActionResult<ScratchCardDto>> GetScratchCard()
    {
        return await _scratchCardsQueries.GetScratchCardAsync(User.GetUserId());
    }

    [Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)]
    [HttpPost("today")]
    public async Task<ActionResult> ScratchToday()
    {
        await _scratchCardsService.ScratchTodayAsync(User.GetUserId());
        return NoContent();
    }
}
