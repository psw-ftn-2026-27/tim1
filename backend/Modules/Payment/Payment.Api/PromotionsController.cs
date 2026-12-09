using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.Products;
using Payment.Application.Promotions;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/promotions")]
[Authorize(Roles = "explorer")]
public sealed class PromotionsController : ControllerBase
{
    private readonly PromotionsService _promotionsService;
    private readonly PromotionsQueries _promotionsQueries;

    public PromotionsController(PromotionsService promotionsService, PromotionsQueries promotionsQueries)
    {
        _promotionsService = promotionsService;
        _promotionsQueries = promotionsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PromotionDto>>> GetPromotions(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        return await _promotionsQueries.GetPromotionsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("owned-products")]
    public async Task<ActionResult<List<OwnedProductDto>>> GetOwnedProducts()
    {
        return await _promotionsQueries.GetOwnedProductsAsync(User.GetUserId());
    }

    [HttpGet("{promotionId:guid}")]
    public async Task<ActionResult<PromotionDto>> GetPromotion(Guid promotionId)
    {
        return await _promotionsQueries.GetPromotionAsync(User.GetUserId(), promotionId);
    }

    [HttpPost]
    public async Task<ActionResult> StartPromotion(StartPromotionDto dto)
    {
        await _promotionsService.StartPromotionAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{promotionId:guid}")]
    public async Task<ActionResult> ChangePromotion(Guid promotionId, ChangePromotionDto dto)
    {
        await _promotionsService.ChangePromotionAsync(User.GetUserId(), promotionId, dto);
        return NoContent();
    }

    [HttpPost("{promotionId:guid}/stop")]
    public async Task<ActionResult> StopPromotion(Guid promotionId)
    {
        await _promotionsService.CancelPromotionAsync(User.GetUserId(), promotionId);
        return NoContent();
    }
}
