using Exploration.Application.TourSurveyResponding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-surveys")]
[Authorize(Roles = "explorer")]
public sealed class TourSurveyRespondingController : ControllerBase
{
    private readonly TourSurveyRespondingService _respondingService;
    private readonly TourSurveyRespondingQueries _respondingQueries;

    public TourSurveyRespondingController(
        TourSurveyRespondingService respondingService,
        TourSurveyRespondingQueries respondingQueries)
    {
        _respondingService = respondingService;
        _respondingQueries = respondingQueries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<PageResult<PublishedTourSurveyDto>>> GetPublished(
        [FromQuery] TourSurveyAnswerFilter filter = TourSurveyAnswerFilter.All,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return await _respondingQueries.GetPublishedAsync(User.GetUserId(), filter, page, pageSize);
    }

    [HttpGet("{id:guid}/respondable")]
    public async Task<ActionResult<RespondableTourSurveyDto>> GetTourSurvey(Guid id)
    {
        return await _respondingQueries.GetTourSurveyAsync(id, User.GetUserId());
    }

    [HttpPost("{id:guid}/response")]
    public async Task<ActionResult> AddResponse(Guid id, TourSurveyResponseDto dto)
    {
        await _respondingService.AddResponseAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{id:guid}/response")]
    public async Task<ActionResult> ChangeResponse(Guid id, TourSurveyResponseDto dto)
    {
        await _respondingService.ChangeResponseAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/response")]
    public async Task<ActionResult> DeleteResponse(Guid id)
    {
        await _respondingService.DeleteResponseAsync(id, User.GetUserId());
        return NoContent();
    }
}
