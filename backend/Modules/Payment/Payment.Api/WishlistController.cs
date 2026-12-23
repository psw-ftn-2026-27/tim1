using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.Products;
using Payment.Application.Wishlists;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/wishlist")]
[Authorize(Roles = "explorer")]
public sealed class WishlistController : ControllerBase
{
    private readonly WishlistService _wishlistService;
    private readonly WishlistQueries _wishlistQueries;

    public WishlistController(WishlistService wishlistService, WishlistQueries wishlistQueries)
    {
        _wishlistService = wishlistService;
        _wishlistQueries = wishlistQueries;
    }

    [HttpGet]
    public async Task<ActionResult<List<WishlistItemDto>>> GetWishlist()
    {
        return await _wishlistQueries.GetWishlistAsync(User.GetUserId());
    }

    [HttpPost("items")]
    public async Task<ActionResult> AddItem(ProductReferenceDto dto)
    {
        await _wishlistService.AddItemAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("items/{type}/{entityId:guid}")]
    public async Task<ActionResult> RemoveItem([FromRoute] ProductReferenceDto dto)
    {
        await _wishlistService.RemoveItemAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
