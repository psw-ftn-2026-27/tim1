using Exploration.Application.TourSurveyResults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-surveys")]
[Authorize(Roles = "explorer")]
public sealed class TourSurveyResultsController : ControllerBase
{
    private readonly TourSurveyResultsQueries _resultsQueries;

    public TourSurveyResultsController(TourSurveyResultsQueries resultsQueries)
    {
        _resultsQueries = resultsQueries;
    }

    [HttpGet("{id:guid}/results")]
    public async Task<ActionResult<TourSurveyResultsDto>> GetResults(Guid id)
    {
        return await _resultsQueries.GetTourSurveyResultsAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/tour-suggestion")]
    public async Task<ActionResult<TourSuggestionDto?>> GetTourSuggestion(Guid id)
    {
        return await _resultsQueries.GetTourSuggestionAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/responses")]
    public async Task<ActionResult<PageResult<TourSurveyAnswerDto>>> GetResponses(Guid id, int page = 1, int pageSize = 10)
    {
        return await _resultsQueries.GetTourSurveyResponsesAsync(id, User.GetUserId(), page, pageSize);
    }
}
