using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Search.Application.GlobalSearch;

namespace Search.Api;

[ApiController]
[Route("api/search")]
[Authorize]
public sealed class GlobalSearchController : ControllerBase
{
    private readonly GlobalSearchQueries _searchQueries;

    public GlobalSearchController(GlobalSearchQueries searchQueries)
    {
        _searchQueries = searchQueries;
    }

    [HttpGet]
    public async Task<ActionResult<SearchResultDto>> Search([FromQuery] string? q)
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList();
        return await _searchQueries.SearchAsync(q, roles);
    }
}
