using Games.Application.Postcards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/postcards")]
[Authorize(Roles = "explorer")]
public sealed class PostcardsController : ControllerBase
{
    private readonly PostcardsService _service;
    private readonly PostcardsQueries _queries;

    public PostcardsController(PostcardsService service, PostcardsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpPut("{sessionId:guid}")]
    public async Task<ActionResult<Guid>> Save(Guid sessionId, SavePostcardDto dto)
    {
        return await _service.SaveAsync(User.GetUserId(), sessionId, dto);
    }

    [HttpGet("{sessionId:guid}")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<PostcardDto>> Get(Guid sessionId)
    {
        return await _queries.GetAsync(User.GetUserId(), sessionId);
    }

    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<PageResult<PostcardDto>>> GetAlbum(int page = 1, int pageSize = 20)
    {
        return await _queries.GetAlbumAsync(User.GetUserId(), page, pageSize);
    }
}
