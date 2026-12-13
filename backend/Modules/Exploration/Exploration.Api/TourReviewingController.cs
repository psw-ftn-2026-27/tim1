using Exploration.Application.TourReviewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-reviews")]
[Authorize(Roles = "explorer")]
public sealed class TourReviewingController : ControllerBase
{
    private readonly TourReviewingService _reviewingService;
    private readonly TourReviewingQueries _reviewingQueries;

    public TourReviewingController(TourReviewingService reviewingService, TourReviewingQueries reviewingQueries)
    {
        _reviewingService = reviewingService;
        _reviewingQueries = reviewingQueries;
    }

    [Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)]
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateTourReviewDto dto)
    {
        return await _reviewingService.CreateAsync(User.GetUserId(), dto);
    }

    [Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdateTourReviewDto dto)
    {
        await _reviewingService.UpdateAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpGet("mine/{tourId:guid}")]
    public async Task<ActionResult<TourReviewDto>> GetMyReview(Guid tourId)
    {
        return await _reviewingQueries.GetMyReviewAsync(User.GetUserId(), tourId);
    }

    [HttpGet("tours/{tourId:guid}/overview")]
    public async Task<ActionResult<TourReviewOverviewDto>> GetOverview(Guid tourId)
    {
        return await _reviewingQueries.GetOverviewAsync(tourId);
    }

    [HttpGet("tours/{tourId:guid}")]
    public async Task<ActionResult<PageResult<TourReviewListItemDto>>> GetTourReviews(
        Guid tourId,
        [FromQuery] TourReviewSortOrder sort = TourReviewSortOrder.Newest,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return await _reviewingQueries.GetTourReviewsAsync(tourId, sort, page, pageSize);
    }

    // Returns the image file itself (image/webp), not a JSON DTO.
    [HttpGet("{id:guid}/images/{imageId:guid}")]
    public async Task<ActionResult> GetReviewImage(Guid id, Guid imageId)
    {
        var image = await _reviewingQueries.GetReviewImageAsync(id, imageId);
        return File(image.Content, image.ContentType);
    }
}
