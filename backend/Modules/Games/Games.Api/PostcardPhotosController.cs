using Games.Application.PostcardPhotos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/postcards/photos")]
[Authorize(Roles = "explorer")]
public sealed class PostcardPhotosController : ControllerBase
{
    private readonly PostcardPhotosService _service;
    private readonly PostcardPhotosQueries _queries;

    public PostcardPhotosController(PostcardPhotosService service, PostcardPhotosQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Upload(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return await _service.UploadAsync(User.GetUserId(), content);
    }

    [HttpGet("{photoId:guid}")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult> Get(Guid photoId)
    {
        var photo = await _queries.GetAsync(User.GetUserId(), photoId);
        return File(photo.Content, photo.ContentType);
    }
}
