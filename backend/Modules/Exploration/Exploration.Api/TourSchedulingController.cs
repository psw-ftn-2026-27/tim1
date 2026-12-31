using Exploration.Application.TourScheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-bookings")]
[Authorize(Roles = "explorer")]
public sealed class TourSchedulingController : ControllerBase
{
    private readonly TourSchedulingService _schedulingService;
    private readonly TourSchedulingQueries _schedulingQueries;

    public TourSchedulingController(TourSchedulingService schedulingService, TourSchedulingQueries schedulingQueries)
    {
        _schedulingService = schedulingService;
        _schedulingQueries = schedulingQueries;
    }

    [HttpPost]
    public async Task<ActionResult> Book(BookTourDto dto)
    {
        await _schedulingService.BookTourAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/decline-suggestion")]
    public async Task<ActionResult> DeclineSuggestion(Guid id)
    {
        await _schedulingService.DeclineSuggestionAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult> Cancel(Guid id)
    {
        await _schedulingService.CancelBookingAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<List<TourBookingDto>>> GetMyBookings()
    {
        return await _schedulingQueries.GetMyBookingsAsync(User.GetUserId());
    }
}
