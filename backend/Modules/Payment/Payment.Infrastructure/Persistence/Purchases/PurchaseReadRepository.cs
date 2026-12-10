using Microsoft.EntityFrameworkCore;
using Payment.Application.DemandAnalytics;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Products;

namespace Payment.Infrastructure.Persistence.Purchases;

internal sealed class PurchaseReadRepository : IPurchaseReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public PurchaseReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> HasPurchasedAsync(Guid buyerId, ProductReference reference)
    {
        return _dbContext.Purchases.AnyAsync(purchase =>
            purchase.BuyerId == buyerId
            && purchase.Reference.EntityType == reference.EntityType
            && purchase.Reference.EntityId == reference.EntityId);
    }

    public Task<bool> HasAnyPurchaseAsync(ProductReference reference)
    {
        return _dbContext.Purchases.AnyAsync(purchase =>
            purchase.Reference.EntityType == reference.EntityType
            && purchase.Reference.EntityId == reference.EntityId);
    }

    public Task<List<Guid>> GetPurchasedEntityIdsAsync(Guid buyerId, ProductType type)
    {
        return _dbContext.Purchases
            .Where(purchase => purchase.BuyerId == buyerId && purchase.Reference.EntityType == type)
            .Select(purchase => purchase.Reference.EntityId)
            .ToListAsync();
    }

    public Task<List<ProductReferenceDto>> GetPurchasedReferencesAsync(Guid buyerId)
    {
        return _dbContext.Purchases
            .Where(purchase => purchase.BuyerId == buyerId)
            .Select(purchase => new ProductReferenceDto(
                purchase.Reference.EntityType, purchase.Reference.EntityId))
            .ToListAsync();
    }

    public async Task<List<DailyPurchasesDto>> GetDailyPurchasesAsync(ProductReference reference, DateTime since)
    {
        var days = await _dbContext.Purchases
            .Where(purchase =>
                purchase.Reference.EntityType == reference.EntityType
                && purchase.Reference.EntityId == reference.EntityId
                && purchase.PurchasedAt >= since)
            .GroupBy(purchase => purchase.PurchasedAt.Date)
            .Select(day => new { Day = day.Key, Purchases = day.Count() })
            .ToListAsync();

        return days
            .Select(day => new DailyPurchasesDto(DateOnly.FromDateTime(day.Day), day.Purchases))
            .ToList();
    }

}
