using Games.Application.SocialChallengeParticipation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/play/social-challenges")]
[Authorize(Roles = "explorer")]
public sealed class SocialChallengeParticipationController : ControllerBase
{
    private readonly SocialChallengeParticipationService _service;
    private readonly SocialChallengeParticipationQueries _queries;

    public SocialChallengeParticipationController(
        SocialChallengeParticipationService service, SocialChallengeParticipationQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<AvailableSocialChallengeDto>>> GetAvailable(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetAvailableAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SocialChallengeParticipationDto>> GetParticipation(Guid id)
    {
        return await _queries.GetParticipationAsync(User.GetUserId(), id);
    }

    [HttpPut("position")]
    public async Task<ActionResult> SavePosition(SaveSocialChallengePositionDto dto)
    {
        await _service.SavePositionAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<ActionResult> Activate(Guid id)
    {
        await _service.ActivateAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("{id:guid}/executions/{executionId:guid}/presence")]
    public async Task<ActionResult> CheckPresence(Guid id, Guid executionId)
    {
        await _service.CheckPresenceAsync(User.GetUserId(), id, executionId);
        return NoContent();
    }
}
