using Games.Application.SecretRestaurant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/secret-restaurant")]
[Authorize(Roles = "explorer")]
public sealed class SecretRestaurantController : ControllerBase
{
    private readonly SecretRestaurantService _service;
    private readonly SecretRestaurantQueries _queries;

    public SecretRestaurantController(SecretRestaurantService service, SecretRestaurantQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("today")]
    public async Task<ActionResult<SecretRestaurantDto>> GetToday()
    {
        return await _queries.GetTodayAsync(User.GetUserId());
    }

    [HttpPost("today/start")]
    public async Task<ActionResult> StartToday()
    {
        await _service.StartTodayAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPost("today/guesses")]
    public async Task<ActionResult> GuessToday(GuessPlaceDto dto)
    {
        await _service.GuessTodayAsync(dto.FoodPlaceId, User.GetUserId());
        return NoContent();
    }

    [HttpGet("discovered")]
    public async Task<ActionResult<DiscoveredPlacesDto>> GetDiscovered()
    {
        return await _queries.GetDiscoveredAsync(User.GetUserId());
    }

    // Returns the image itself (image/webp), not a JSON DTO.
    [HttpGet("rounds/{roundId:guid}/photo/{step:int}")]
    public async Task<ActionResult> GetPhoto(Guid roundId, int step)
    {
        var photo = await _queries.GetPhotoAsync(roundId, step, User.GetUserId());
        return File(photo.Content, photo.ContentType);
    }

    [HttpPost("rounds/{roundId:guid}/directions")]
    public async Task<ActionResult> RequestDirections(Guid roundId)
    {
        await _service.RequestDirectionsAsync(roundId, User.GetUserId());
        return NoContent();
    }

    [HttpPost("rounds/{roundId:guid}/arrival")]
    public async Task<ActionResult> Arrive(Guid roundId)
    {
        await _service.ArriveAsync(roundId, User.GetUserId());
        return NoContent();
    }
}
