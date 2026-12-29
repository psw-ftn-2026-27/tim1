using Hospitality.Application.PartnershipApplications;
using Hospitality.Application.PartnershipReview;
using Hospitality.Domain.PartnershipApplications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Hospitality.Api;

[ApiController]
[Route("api/hospitality/applications")]
[Authorize(Roles = "administrator")]
public sealed class PartnershipReviewController : ControllerBase
{
    private readonly PartnershipReviewService _reviewService;
    private readonly PartnershipReviewQueries _reviewQueries;

    public PartnershipReviewController(
        PartnershipReviewService reviewService,
        PartnershipReviewQueries reviewQueries)
    {
        _reviewService = reviewService;
        _reviewQueries = reviewQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PartnershipApplicationSummaryDto>>> GetApplications(
        [FromQuery] ApplicationStatus? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        return await _reviewQueries.GetApplicationsAsync(status, page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PartnershipApplicationDto>> GetApplication(Guid id)
    {
        return await _reviewQueries.GetApplicationAsync(id);
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult> Accept(Guid id, AcceptApplicationDto dto)
    {
        await _reviewService.AcceptAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult> Reject(Guid id, RejectApplicationDto dto)
    {
        await _reviewService.RejectAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/invitation")]
    public async Task<ActionResult> ResendInvitation(Guid id)
    {
        await _reviewService.ResendInvitationAsync(id);
        return NoContent();
    }
}
