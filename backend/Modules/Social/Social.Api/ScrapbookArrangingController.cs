using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.ScrapbookArranging;
using Social.Application.Scrapbooks;

namespace Social.Api;

// Always the caller's own scrapbook, because nobody else may change it (P1).
[ApiController]
[Route("api/social/scrapbook")]
[Authorize(Roles = "explorer")]
public sealed class ScrapbookArrangingController : ControllerBase
{
    private readonly ScrapbookArrangingService _arrangingService;

    public ScrapbookArrangingController(ScrapbookArrangingService arrangingService)
    {
        _arrangingService = arrangingService;
    }

    [HttpPut]
    public async Task<ActionResult> Arrange(ScrapbookDto dto)
    {
        await _arrangingService.ArrangeAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
