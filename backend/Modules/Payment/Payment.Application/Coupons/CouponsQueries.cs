using Payment.Application.Products;
using Shared.Domain;

namespace Payment.Application.Coupons;

public sealed class CouponsQueries
{
    private readonly ICouponReadRepository _couponReadRepository;
    private readonly IProductReadRepository _productReadRepository;

    public CouponsQueries(
        ICouponReadRepository couponReadRepository,
        IProductReadRepository productReadRepository)
    {
        _couponReadRepository = couponReadRepository;
        _productReadRepository = productReadRepository;
    }

    public Task<PageResult<CouponDto>> GetCouponsAsync(Guid ownerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _couponReadRepository.GetCouponsOfOwnerAsync(ownerId, page, pageSize);
    }

    /// <summary>The products a coupon of this owner may be tied to, kept at its own address.</summary>
    public Task<List<OwnedProductDto>> GetOwnedProductsAsync(Guid ownerId)
    {
        return _productReadRepository.GetOwnedProductsAsync(ownerId);
    }
}
