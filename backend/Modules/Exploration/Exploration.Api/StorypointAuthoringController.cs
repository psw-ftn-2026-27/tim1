using Exploration.Application.StorypointAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class StorypointAuthoringController : ControllerBase
{
    private readonly StorypointAuthoringService _storypointService;
    private readonly StorypointAuthoringQueries _storypointQueries;

    public StorypointAuthoringController(
        StorypointAuthoringService storypointService,
        StorypointAuthoringQueries storypointQueries)
    {
        _storypointService = storypointService;
        _storypointQueries = storypointQueries;
    }

    [HttpPost("{id:guid}/storypoints")]
    public async Task<ActionResult> AddStorypoint(Guid id, AddStorypointDto dto)
    {
        await _storypointService.AddStorypointAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{id:guid}/storypoints/{storypointId:guid}")]
    public async Task<ActionResult> UpdateStorypoint(Guid id, Guid storypointId, UpdateStorypointDto dto)
    {
        await _storypointService.UpdateStorypointAsync(id, User.GetUserId(), storypointId, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/storypoints/{storypointId:guid}")]
    public async Task<ActionResult> RemoveStorypoint(Guid id, Guid storypointId)
    {
        await _storypointService.RemoveStorypointAsync(id, User.GetUserId(), storypointId);
        return NoContent();
    }

    [HttpGet("{id:guid}/storypoints")]
    public async Task<ActionResult<List<StorypointDto>>> GetStorypoints(Guid id)
    {
        return await _storypointQueries.GetStorypointsAsync(id, User.GetUserId());
    }
}
