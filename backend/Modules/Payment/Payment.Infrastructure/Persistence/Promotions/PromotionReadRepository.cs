using Microsoft.EntityFrameworkCore;
using Payment.Application.Promotions;
using Payment.Domain.Promotions;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Promotions;

internal sealed class PromotionReadRepository : IPromotionReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public PromotionReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The status mirrors Promotion.StatusAt, because a list is projected and never loads aggregates.
    public async Task<PageResult<PromotionDto>> GetOfOwnerAsync(Guid ownerId, int page, int pageSize)
    {
        var now = DateTime.UtcNow;
        var promotions = _dbContext.Promotions.Where(promotion => promotion.OwnerId == ownerId);
        var totalCount = await promotions.CountAsync();

        var items = await promotions
            .OrderByDescending(promotion => promotion.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Join(
                _dbContext.Products,
                promotion => promotion.ProductId,
                product => product.Id,
                (promotion, product) => new { promotion, product })
            .OrderByDescending(pair => pair.promotion.CreatedAt)
            .Select(pair => new PromotionDto(
                pair.promotion.Id,
                pair.promotion.ProductId,
                pair.product.Name,
                pair.promotion.Percent,
                pair.promotion.Period.StartsAt,
                pair.promotion.Period.EndsAt,
                pair.promotion.CancelledAt != null ? PromotionStatus.Cancelled
                    : pair.promotion.Period.StartsAt > now ? PromotionStatus.Scheduled
                    : pair.promotion.Period.EndsAt < now ? PromotionStatus.Past
                    : PromotionStatus.Running))
            .ToListAsync();

        return new PageResult<PromotionDto>(items, totalCount);
    }
}
