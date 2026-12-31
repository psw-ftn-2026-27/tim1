using Games.Application.GastroChallengeBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/gastro-challenges")]
[Authorize(Roles = "administrator,explorer,venue")]
public sealed class GastroChallengeBrowsingController : ControllerBase
{
    private readonly GastroChallengeBrowsingQueries _queries;

    public GastroChallengeBrowsingController(GastroChallengeBrowsingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OngoingGastroChallengeDto>>> GetOngoing()
    {
        return Ok(await _queries.GetOngoingAsync());
    }

    [HttpGet("finished")]
    public async Task<ActionResult<PageResult<FinishedGastroChallengeDto>>> GetFinished(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetFinishedAsync(page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GastroChallengeDto>> GetById(Guid id)
    {
        return await _queries.GetByIdAsync(id);
    }

    [HttpGet("{id:guid}/entries")]
    public async Task<ActionResult<IReadOnlyList<GastroChallengeEntryDto>>> GetEntries(Guid id)
    {
        return Ok(await _queries.GetEntriesAsync(id));
    }

    // Returns the image file itself (image/webp), not a JSON DTO.
    [HttpGet("{id:guid}/entries/images/{imageId:guid}")]
    public async Task<ActionResult> GetEntryImage(Guid id, Guid imageId)
    {
        var image = await _queries.GetEntryImageAsync(id, imageId);
        return File(image.Content, image.ContentType);
    }
}
