using Exploration.Application.TourSurveyAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-surveys")]
[Authorize(Roles = "explorer")]
public sealed class TourSurveyAuthoringController : ControllerBase
{
    private readonly TourSurveyAuthoringService _authoringService;
    private readonly TourSurveyAuthoringQueries _authoringQueries;

    public TourSurveyAuthoringController(
        TourSurveyAuthoringService authoringService,
        TourSurveyAuthoringQueries authoringQueries)
    {
        _authoringService = authoringService;
        _authoringQueries = authoringQueries;
    }

    [HttpPost]
    public async Task<ActionResult> Create(CreateTourSurveyDto dto)
    {
        await _authoringService.CreateAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult> Close(Guid id)
    {
        await _authoringService.CloseAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/reopen")]
    public async Task<ActionResult> Reopen(Guid id)
    {
        await _authoringService.ReopenAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _authoringService.DeleteAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<TourSurveyDto>>> GetMine()
    {
        return await _authoringQueries.GetByAuthorAsync(User.GetUserId());
    }
}
