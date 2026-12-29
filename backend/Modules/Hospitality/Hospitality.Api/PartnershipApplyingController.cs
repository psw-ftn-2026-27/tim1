using Hospitality.Application.PartnershipApplying;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shared.Api;

namespace Hospitality.Api;

[ApiController]
[Route("api/hospitality/applications")]
public sealed class PartnershipApplyingController : ControllerBase
{
    private readonly PartnershipApplyingService _applyingService;

    public PartnershipApplyingController(PartnershipApplyingService applyingService)
    {
        _applyingService = applyingService;
    }

    // Anonymous on purpose: the applicant gets an account only after the application is accepted.
    // It sends a mail to an address nobody has verified, hence the limit.
    [EnableRateLimiting(RateLimitPolicies.PublicForm)]
    [HttpPost]
    public async Task<ActionResult> Submit(SubmitApplicationDto dto)
    {
        await _applyingService.SubmitAsync(dto);
        return NoContent();
    }
}
