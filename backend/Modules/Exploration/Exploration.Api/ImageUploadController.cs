using Exploration.Application.ImageUpload;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

// An image is uploaded the same way wherever it ends up; the screen that attaches it decides
// the address, so each screen uploads under its own part of the API.
[ApiController]
[Authorize(Roles = "explorer")]
public sealed class ImageUploadController : ControllerBase
{
    private readonly ImageUploadService _imageUploadService;

    public ImageUploadController(ImageUploadService imageUploadService)
    {
        _imageUploadService = imageUploadService;
    }

    // The request body limit is global (Host.Api), so these endpoints need no size attribute;
    // the shared image processor checks the file size again while reading it.
    [HttpPost("api/exploration/tours/keypoint-images")]
    public async Task<ActionResult<Guid>> UploadKeypointImage(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return await _imageUploadService.UploadImageAsync(User.GetUserId(), content);
    }

    [HttpPost("api/exploration/tour-reviews/images")]
    public async Task<ActionResult<Guid>> UploadReviewImage(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return await _imageUploadService.UploadImageAsync(User.GetUserId(), content);
    }
}
