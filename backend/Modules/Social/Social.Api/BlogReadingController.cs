using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;
using Social.Application.BlogReading;
using Social.Application.Blogs;

namespace Social.Api;

[ApiController]
[Route("api/social/blogs")]
[Authorize]
public sealed class BlogReadingController : ControllerBase
{
    private readonly BlogReadingQueries _readingQueries;

    public BlogReadingController(BlogReadingQueries readingQueries)
    {
        _readingQueries = readingQueries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<PageResult<BlogDto>>> GetPublished([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _readingQueries.GetVisibleAsync(q, page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BlogDetailDto>> GetById(Guid id)
    {
        return await _readingQueries.GetByIdAsync(id, User.GetUserId());
    }

    // Returns the image file itself (image/webp), not a JSON DTO.
    [HttpGet("{blogId:guid}/images/{imageId:guid}")]
    public async Task<ActionResult> GetPublishedBlogImage(Guid blogId, Guid imageId)
    {
        var image = await _readingQueries.GetVisibleBlogImageAsync(blogId, imageId);
        return File(image.Content, image.ContentType);
    }
}
