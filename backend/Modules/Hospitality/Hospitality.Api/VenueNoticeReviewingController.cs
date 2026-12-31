using Hospitality.Application.VenueNoticeReviewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Hospitality.Api;

[ApiController]
[Route("api/hospitality/venues")]
[Authorize(Roles = "venue")]
public sealed class VenueNoticeReviewingController : ControllerBase
{
    private readonly VenueNoticeReviewingService _reviewingService;
    private readonly VenueNoticeReviewingQueries _reviewingQueries;

    public VenueNoticeReviewingController(VenueNoticeReviewingService reviewingService, VenueNoticeReviewingQueries reviewingQueries)
    {
        _reviewingService = reviewingService;
        _reviewingQueries = reviewingQueries;
    }

    // The day is the local day in Serbia.
    [HttpGet("mine/notices")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<VenueNoticesDayDto>> GetNotices([FromQuery] DateOnly day)
    {
        return await _reviewingQueries.GetNoticesAsync(User.GetUserId(), day);
    }

    [HttpPost("mine/notices/{noticeId:guid}/confirm")]
    public async Task<ActionResult> Confirm(Guid noticeId)
    {
        await _reviewingService.ConfirmNoticeAsync(User.GetUserId(), noticeId);
        return NoContent();
    }

    [HttpPost("mine/notices/{noticeId:guid}/reject")]
    public async Task<ActionResult> Reject(Guid noticeId)
    {
        await _reviewingService.RejectNoticeAsync(User.GetUserId(), noticeId);
        return NoContent();
    }
}
