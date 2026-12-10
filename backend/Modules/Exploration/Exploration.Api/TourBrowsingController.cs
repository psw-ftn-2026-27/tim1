using Exploration.Application.TourBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize]
public sealed class TourBrowsingController : ControllerBase
{
    private readonly TourBrowsingService _browsingService;
    private readonly TourBrowsingQueries _browsingQueries;

    public TourBrowsingController(TourBrowsingService browsingService, TourBrowsingQueries browsingQueries)
    {
        _browsingService = browsingService;
        _browsingQueries = browsingQueries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<PageResult<PricedTourDto>>> GetPublished([FromQuery] TourSearchDto search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _browsingQueries.GetPublishedAsync(search, page, pageSize);
    }

    [HttpGet("{id:guid}/preview")]
    public async Task<ActionResult<TourPreviewDto>> GetTourPreview(Guid id)
    {
        return await _browsingQueries.GetTourPreviewAsync(User.GetUserId(), id);
    }

    // Returns the image file itself (image/webp), not a JSON DTO.
    [HttpGet("{id:guid}/preview/keypoints/{keypointId:guid}/image")]
    public async Task<ActionResult> GetKeypointImage(Guid id, Guid keypointId)
    {
        var image = await _browsingQueries.GetKeypointImageAsync(User.GetUserId(), id, keypointId);
        return File(image.Content, image.ContentType);
    }

    [HttpPost("location-searches")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> RecordLocationSearch(TourSearchDto search)
    {
        await _browsingService.RecordLocationSearchAsync(User.GetUserId(), search);
        return NoContent();
    }
}
