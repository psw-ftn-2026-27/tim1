using Payment.Application.Purchases;
using Payment.Domain.Products;

namespace Payment.Application.PurchaseVerification;

/// <summary>
/// Answers who owns a product: whether one user bought it, whether anyone did, and which
/// products of one kind a user bought. The module
/// that owns the content asks this through Payment's contract, because a purchase is Payment's
/// own record.
/// </summary>
public sealed class PurchaseVerificationQueries
{
    private readonly IPurchaseReadRepository _purchaseReadRepository;

    public PurchaseVerificationQueries(IPurchaseReadRepository purchaseReadRepository)
    {
        _purchaseReadRepository = purchaseReadRepository;
    }

    public Task<bool> HasPurchasedAsync(Guid userId, ProductReference reference)
    {
        return _purchaseReadRepository.HasPurchasedAsync(userId, reference);
    }

    public Task<bool> HasAnyPurchaseAsync(ProductReference reference)
    {
        return _purchaseReadRepository.HasAnyPurchaseAsync(reference);
    }

    public Task<List<Guid>> GetPurchasedEntityIdsAsync(Guid userId, ProductType type)
    {
        return _purchaseReadRepository.GetPurchasedEntityIdsAsync(userId, type);
    }
}
