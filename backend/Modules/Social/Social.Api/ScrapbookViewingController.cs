using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Social.Application.Scrapbooks;
using Social.Application.ScrapbookViewing;

namespace Social.Api;

// Every signed-in user may see a scrapbook (P2). The postcards and their photos are not cached,
// so a postcard taken out of the scrapbook does not stay available in the browser (P9).
[ApiController]
[Route("api/social/profiles/{userId:guid}/scrapbook")]
[Authorize]
public sealed class ScrapbookViewingController : ControllerBase
{
    private readonly ScrapbookViewingQueries _viewingQueries;

    public ScrapbookViewingController(ScrapbookViewingQueries viewingQueries)
    {
        _viewingQueries = viewingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<ScrapbookDto>> GetScrapbook(Guid userId)
    {
        return await _viewingQueries.GetScrapbookAsync(userId);
    }

    [HttpGet("postcards")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<List<VisiblePostcardDto>>> GetPostcards(Guid userId)
    {
        return await _viewingQueries.GetPostcardsAsync(userId);
    }

    // Returns the image file itself, not a JSON DTO.
    [HttpGet("postcards/{postcardId:guid}/photo")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult> GetPostcardPhoto(Guid userId, Guid postcardId)
    {
        var photo = await _viewingQueries.GetPostcardPhotoAsync(userId, postcardId);
        return File(photo.Content, photo.ContentType);
    }
}
