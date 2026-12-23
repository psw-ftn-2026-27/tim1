using Games.Application.QuestImages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/quests/{questId:guid}/photos")]
[Authorize(Roles = "explorer")]
public sealed class QuestImagesController : ControllerBase
{
    private readonly QuestImagesService _service;
    private readonly QuestImagesQueries _queries;

    public QuestImagesController(QuestImagesService service, QuestImagesQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> UploadPhoto(Guid questId, IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return await _service.UploadPhotoAsync(questId, User.GetUserId(), content);
    }

    [HttpGet("{photoId:guid}")]
    public async Task<ActionResult> GetPhoto(Guid questId, Guid photoId)
    {
        var photo = await _queries.GetPhotoAsync(questId, photoId, User.GetUserId());
        return File(photo.Content, photo.ContentType);
    }
}
