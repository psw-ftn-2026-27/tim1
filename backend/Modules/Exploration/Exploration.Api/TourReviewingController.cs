using Exploration.Application.TourReviewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-reviews")]
[Authorize(Roles = "explorer")]
public sealed class TourReviewingController : ControllerBase
{
    private readonly TourReviewingService _reviewingService;

    public TourReviewingController(TourReviewingService reviewingService)
    {
        _reviewingService = reviewingService;
    }

    [Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)]
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateTourReviewDto dto)
    {
        return await _reviewingService.CreateAsync(User.GetUserId(), dto);
    }
}
