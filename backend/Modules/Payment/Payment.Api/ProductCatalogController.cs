using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.ProductCatalog;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/products")]
[Authorize(Roles = "explorer")]
public sealed class ProductCatalogController : ControllerBase
{
    private readonly ProductCatalogQueries _productCatalogQueries;

    public ProductCatalogController(ProductCatalogQueries productCatalogQueries)
    {
        _productCatalogQueries = productCatalogQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<ProductDto>>> GetProducts(
        bool onlyDiscounted = false,
        ProductSortOrder sort = ProductSortOrder.Name,
        int page = 1,
        int pageSize = 12)
    {
        return await _productCatalogQueries.GetProductsAsync(
            User.GetUserId(), onlyDiscounted, sort, page, pageSize);
    }
}
