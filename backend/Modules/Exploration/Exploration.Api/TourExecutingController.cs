using Exploration.Application.TourExecuting;
using Exploration.Application.Tours;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-executions")]
[Authorize(Roles = "explorer")]
public sealed class TourExecutingController : ControllerBase
{
    private readonly TourExecutingService _executingService;
    private readonly TourExecutingQueries _executingQueries;

    public TourExecutingController(TourExecutingService executingService, TourExecutingQueries executingQueries)
    {
        _executingService = executingService;
        _executingQueries = executingQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Start(StartTourExecutionDto dto)
    {
        return await _executingService.StartAsync(User.GetUserId(), dto);
    }

    [HttpPost("{id:guid}/position-checks")]
    public async Task<ActionResult> CheckPosition(Guid id)
    {
        await _executingService.CheckPositionAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult> Complete(Guid id)
    {
        await _executingService.CompleteAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("{id:guid}/abandon")]
    public async Task<ActionResult> Abandon(Guid id)
    {
        await _executingService.AbandonAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<TourExecutionDto>> GetSession(Guid id)
    {
        return await _executingQueries.GetSessionAsync(User.GetUserId(), id);
    }

    [HttpGet("{id:guid}/collection")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<StoryCollectionDto>> GetStoryCollection(Guid id)
    {
        return await _executingQueries.GetStoryCollectionAsync(User.GetUserId(), id);
    }

    [HttpGet("tours/{tourId:guid}/collection")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<TourStoryCollectionDto>> GetTourStoryCollection(Guid tourId)
    {
        return await _executingQueries.GetTourStoryCollectionAsync(User.GetUserId(), tourId);
    }

    [HttpGet("purchased-tours")]
    public async Task<ActionResult<List<PurchasedTourDto>>> GetMyPurchasedTours()
    {
        return await _executingQueries.GetMyPurchasedToursAsync(User.GetUserId());
    }

    [HttpGet("completed")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<PageResult<CompletedTourExecutionDto>>> GetCompletedSessions(int page = 1, int pageSize = 20)
    {
        return await _executingQueries.GetCompletedSessionsAsync(User.GetUserId(), page, pageSize);
    }
}
