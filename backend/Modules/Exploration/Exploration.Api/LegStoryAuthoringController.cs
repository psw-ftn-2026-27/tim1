using Exploration.Application.LegStoryAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class LegStoryAuthoringController : ControllerBase
{
    private readonly LegStoryAuthoringService _legStoryService;

    public LegStoryAuthoringController(LegStoryAuthoringService legStoryService)
    {
        _legStoryService = legStoryService;
    }

    [HttpPut("{id:guid}/keypoints/{keypointId:guid}/leg-story")]
    public async Task<ActionResult> SetLegStory(Guid id, Guid keypointId, SetLegStoryDto dto)
    {
        await _legStoryService.SetLegStoryAsync(id, User.GetUserId(), keypointId, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/keypoints/{keypointId:guid}/leg-story")]
    public async Task<ActionResult> RemoveLegStory(Guid id, Guid keypointId)
    {
        await _legStoryService.RemoveLegStoryAsync(id, User.GetUserId(), keypointId);
        return NoContent();
    }
}
