using Payment.Application.WalletFunding;
using Payment.Application.WalletRequestReview;
using Shared.Domain;

namespace Payment.Application.Wallets;

public interface IWalletReadRepository
{
    Task<WalletOverviewDto> GetOverviewAsync(Guid ownerId);

    /// <summary>The money the owner can spend, zero when they have no wallet.</summary>
    Task<decimal> GetAvailableBalanceAsync(Guid ownerId);

    /// <summary>One page of decided requests of both kinds, newest decision first. The names are left empty.</summary>
    Task<PageResult<DecidedRequestDto>> GetDecidedRequestsAsync(int page, int pageSize);
}
