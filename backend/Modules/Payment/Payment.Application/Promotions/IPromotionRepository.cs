using Payment.Domain.Promotions;

namespace Payment.Application.Promotions;

public interface IPromotionRepository
{
    Task<Promotion?> GetByIdAsync(Guid id);

    /// <summary>
    /// The promotions of the product that are unfinished: their end is not past and they were
    /// not stopped. That is the set a new or changed period may not overlap, because a stopped
    /// promotion gives its period back.
    /// </summary>
    Task<List<Promotion>> GetUnfinishedOfProductAsync(Guid productId);

    /// <summary>The promotions of those products that apply right now, for pricing them.</summary>
    Task<List<Promotion>> GetActiveForProductsAsync(IReadOnlyList<Guid> productIds);

    void Add(Promotion promotion);
}
