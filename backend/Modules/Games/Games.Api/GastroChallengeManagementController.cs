using Games.Application.GastroChallengeManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/gastro-challenges")]
[Authorize(Roles = "administrator")]
public sealed class GastroChallengeManagementController : ControllerBase
{
    private readonly GastroChallengeManagementService _service;

    public GastroChallengeManagementController(GastroChallengeManagementService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Publish(PublishGastroChallengeDto dto)
    {
        return await _service.PublishAsync(dto);
    }
}
