using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.PostcardViewing;

namespace Social.Api;

// Always the caller's own postcards, because nobody else may see the album (P1).
[ApiController]
[Route("api/social/postcards")]
[Authorize(Roles = "explorer")]
public sealed class PostcardViewingController : ControllerBase
{
    private readonly PostcardViewingQueries _viewingQueries;

    public PostcardViewingController(PostcardViewingQueries viewingQueries)
    {
        _viewingQueries = viewingQueries;
    }

    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<List<MyPostcardDto>>> GetMyPostcards()
    {
        return await _viewingQueries.GetMyPostcardsAsync(User.GetUserId());
    }

    // Returns the image file itself, not a JSON DTO.
    [HttpGet("{postcardId:guid}/photo")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult> GetMyPostcardPhoto(Guid postcardId)
    {
        var photo = await _viewingQueries.GetMyPostcardPhotoAsync(User.GetUserId(), postcardId);
        return File(photo.Content, photo.ContentType);
    }
}
