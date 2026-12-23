using Microsoft.EntityFrameworkCore;
using Payment.Application.Promotions;
using Payment.Domain.Promotions;

namespace Payment.Infrastructure.Persistence.Promotions;

internal sealed class PromotionRepository : IPromotionRepository
{
    private readonly PaymentDbContext _dbContext;

    public PromotionRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Promotion?> GetByIdAsync(Guid id)
    {
        return _dbContext.Promotions.FirstOrDefaultAsync(promotion => promotion.Id == id);
    }

    public Task<List<Promotion>> GetUnfinishedOfProductAsync(Guid productId)
    {
        var now = DateTime.UtcNow;

        return _dbContext.Promotions
            .Where(promotion =>
                promotion.ProductId == productId
                && promotion.CancelledAt == null
                && promotion.Period.EndsAt >= now)
            .ToListAsync();
    }

    // The condition mirrors the running state of Promotion.StatusAt, because pricing a whole
    // catalogue must not load the promotions that cannot lower a price.
    public Task<List<Promotion>> GetActiveForProductsAsync(IReadOnlyList<Guid> productIds)
    {
        var ids = productIds.ToList();
        var now = DateTime.UtcNow;

        return _dbContext.Promotions
            .Where(promotion =>
                ids.Contains(promotion.ProductId)
                && promotion.CancelledAt == null
                && promotion.Period.StartsAt <= now
                && promotion.Period.EndsAt >= now)
            .ToListAsync();
    }

    public void Add(Promotion promotion)
    {
        _dbContext.Promotions.Add(promotion);
    }
}
