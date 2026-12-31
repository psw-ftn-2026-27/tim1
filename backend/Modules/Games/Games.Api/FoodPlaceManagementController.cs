using Games.Application.FoodPlaceManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/food-places")]
[Authorize(Roles = "administrator")]
public sealed class FoodPlaceManagementController : ControllerBase
{
    private readonly FoodPlaceManagementService _managementService;

    public FoodPlaceManagementController(FoodPlaceManagementService managementService)
    {
        _managementService = managementService;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateFoodPlaceDto dto)
    {
        return await _managementService.CreateAsync(dto);
    }
}
