using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.ScratchRewards;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/scratch-rewards")]
[Authorize(Roles = "explorer")]
public sealed class ScratchRewardsController : ControllerBase
{
    private readonly ScratchRewardsService _scratchRewardsService;
    private readonly ScratchRewardsQueries _scratchRewardsQueries;

    public ScratchRewardsController(
        ScratchRewardsService scratchRewardsService, ScratchRewardsQueries scratchRewardsQueries)
    {
        _scratchRewardsService = scratchRewardsService;
        _scratchRewardsQueries = scratchRewardsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<ScratchRewardDto>>> GetRewards(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        return await _scratchRewardsQueries.GetRewardsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("offer")]
    public async Task<ActionResult<RewardOfferDto>> GetRewardOffer()
    {
        return await _scratchRewardsQueries.GetRewardOfferAsync(User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult> OfferReward(OfferRewardDto dto)
    {
        await _scratchRewardsService.OfferRewardAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{rewardId:guid}/withdraw")]
    public async Task<ActionResult> WithdrawReward(Guid rewardId)
    {
        await _scratchRewardsService.WithdrawRewardAsync(User.GetUserId(), rewardId);
        return NoContent();
    }
}
