using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.WalletRequestReview;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/wallet/requests")]
[Authorize(Roles = "administrator")]
public sealed class WalletRequestReviewController : ControllerBase
{
    private readonly WalletRequestReviewService _reviewService;
    private readonly WalletRequestReviewQueries _reviewQueries;

    public WalletRequestReviewController(
        WalletRequestReviewService reviewService,
        WalletRequestReviewQueries reviewQueries)
    {
        _reviewService = reviewService;
        _reviewQueries = reviewQueries;
    }

    [HttpGet("pending")]
    public async Task<ActionResult<List<PendingRequestDto>>> GetPendingRequests()
    {
        return await _reviewQueries.GetPendingRequestsAsync();
    }

    [HttpGet("decided")]
    public async Task<ActionResult<PageResult<DecidedRequestDto>>> GetDecidedRequests(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _reviewQueries.GetDecidedRequestsAsync(page, pageSize);
    }

    [HttpGet("top-ups/{id:guid}/similar")]
    public async Task<ActionResult<List<SimilarRequestDto>>> GetSimilarTopUps(Guid id)
    {
        return await _reviewQueries.GetSimilarTopUpsAsync(id);
    }

    [HttpGet("withdrawals/{id:guid}/similar")]
    public async Task<ActionResult<List<SimilarRequestDto>>> GetSimilarWithdrawals(Guid id)
    {
        return await _reviewQueries.GetSimilarWithdrawalsAsync(id);
    }

    [HttpPost("top-ups/{id:guid}/approve")]
    public async Task<ActionResult> ApproveTopUp(Guid id, DecideRequestDto dto)
    {
        await _reviewService.ApproveTopUpAsync(id, dto);
        return NoContent();
    }

    [HttpPost("top-ups/{id:guid}/reject")]
    public async Task<ActionResult> RejectTopUp(Guid id, RejectRequestDto dto)
    {
        await _reviewService.RejectTopUpAsync(id, dto);
        return NoContent();
    }

    [HttpPost("withdrawals/{id:guid}/approve")]
    public async Task<ActionResult> ApproveWithdrawal(Guid id, DecideRequestDto dto)
    {
        await _reviewService.ApproveWithdrawalAsync(id, dto);
        return NoContent();
    }

    [HttpPost("withdrawals/{id:guid}/reject")]
    public async Task<ActionResult> RejectWithdrawal(Guid id, RejectRequestDto dto)
    {
        await _reviewService.RejectWithdrawalAsync(id, dto);
        return NoContent();
    }
}
