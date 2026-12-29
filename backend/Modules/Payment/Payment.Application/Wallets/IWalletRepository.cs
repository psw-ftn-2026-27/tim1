using Payment.Domain.Wallets;

namespace Payment.Application.Wallets;

public interface IWalletRepository
{
    Task<Wallet?> GetByIdAsync(Guid id);
    Task<List<Wallet>> GetByIdsAsync(IReadOnlyCollection<Guid> ids);
    Task<Wallet?> GetByOwnerAsync(Guid ownerId);
    void Add(Wallet wallet);
}
