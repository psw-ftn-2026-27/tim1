using Microsoft.EntityFrameworkCore;
using Payment.Application.WalletFunding;
using Payment.Application.WalletRequestReview;
using Payment.Application.Wallets;
using Payment.Domain.Requests;
using Shared.Domain;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.WithdrawalRequests;

namespace Payment.Infrastructure.Persistence.Wallets;

internal sealed class WalletReadRepository : IWalletReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public WalletReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WalletOverviewDto> GetOverviewAsync(Guid ownerId)
    {
        var wallet = await ProjectToDtos(_dbContext.Wallets.Where(wallet => wallet.OwnerId == ownerId))
            .FirstOrDefaultAsync();

        if (wallet is null)
        {
            return new WalletOverviewDto(0, 0, [], []);
        }

        var topUps = await ProjectToDtos(TopUpsOf(ownerId)).ToListAsync();
        var withdrawals = await ProjectToDtos(WithdrawalsOf(ownerId)).ToListAsync();

        return wallet with
        {
            Requests = [.. topUps.Concat(withdrawals).OrderByDescending(request => request.CreatedAt)]
        };
    }

    // A page across two tables: each table gives its newest decisions up to the end of the page,
    // and the merged result is cut to the page. A decision made before records existed has no
    // decision time, so the submission time orders it, and it has no assessment to show.
    public async Task<PageResult<DecidedRequestDto>> GetDecidedRequestsAsync(int page, int pageSize)
    {
        var take = page * pageSize;
        var decidedTopUps = _dbContext.TopUpRequests.Where(request => request.Status != WalletRequestStatus.Pending);
        var decidedWithdrawals = _dbContext.WithdrawalRequests.Where(request => request.Status != WalletRequestStatus.Pending);
        var totalCount = await decidedTopUps.CountAsync() + await decidedWithdrawals.CountAsync();

        var topUps = await decidedTopUps
            .OrderByDescending(request => request.Decision != null ? request.Decision.DecidedAt : request.CreatedAt)
            .Take(take)
            .Join(
                _dbContext.Wallets,
                request => request.WalletId,
                wallet => wallet.Id,
                (request, wallet) => new StoredRequest(
                    request.Id, WalletRequestType.TopUp, wallet.OwnerId, request.Amount, request.CreatedAt,
                    request.Status, request.RejectionReason, request.Decision))
            .ToListAsync();
        var withdrawals = await decidedWithdrawals
            .OrderByDescending(request => request.Decision != null ? request.Decision.DecidedAt : request.CreatedAt)
            .Take(take)
            .Join(
                _dbContext.Wallets,
                request => request.WalletId,
                wallet => wallet.Id,
                (request, wallet) => new StoredRequest(
                    request.Id, WalletRequestType.Withdrawal, wallet.OwnerId, request.Amount, request.CreatedAt,
                    request.Status, request.RejectionReason, request.Decision))
            .ToListAsync();

        var items = topUps.Concat(withdrawals)
            .OrderByDescending(request => request.Decision?.DecidedAt ?? request.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(request => new DecidedRequestDto(
                request.Id,
                request.Type,
                request.OwnerId,
                string.Empty,
                request.Amount,
                request.CreatedAt,
                request.Status,
                request.RejectionReason,
                request.Decision?.DecidedBy,
                request.Decision?.DecidedAt,
                request.Decision is null ? null : RiskAssessmentTexts.ToDto(request.Decision.Assessment)))
            .ToList();

        return new PageResult<DecidedRequestDto>(items, totalCount);
    }

    private sealed record StoredRequest(
        Guid Id,
        WalletRequestType Type,
        Guid OwnerId,
        decimal Amount,
        DateTime CreatedAt,
        WalletRequestStatus Status,
        string? RejectionReason,
        RequestDecision? Decision);

    private IQueryable<TopUpRequest> TopUpsOf(Guid ownerId)
    {
        return _dbContext.TopUpRequests.Where(request =>
            _dbContext.Wallets.Any(wallet => wallet.Id == request.WalletId && wallet.OwnerId == ownerId));
    }

    private IQueryable<WithdrawalRequest> WithdrawalsOf(Guid ownerId)
    {
        return _dbContext.WithdrawalRequests.Where(request =>
            _dbContext.Wallets.Any(wallet => wallet.Id == request.WalletId && wallet.OwnerId == ownerId));
    }

    private static IQueryable<WalletOverviewDto> ProjectToDtos(IQueryable<Wallet> wallets)
    {
        return wallets
            .Select(wallet => new WalletOverviewDto(
                wallet.AvailableBalance,
                wallet.ReservedBalance,
                wallet.Transactions
                    .OrderByDescending(transaction => transaction.OccurredAt)
                    .Select(transaction => new WalletTransactionDto(
                        transaction.OccurredAt,
                        transaction.Type,
                        transaction.Amount,
                        transaction.BalanceAfter,
                        transaction.ProductName))
                    .ToList(),
                new List<WalletRequestDto>()));
    }

    private static IQueryable<WalletRequestDto> ProjectToDtos(IQueryable<TopUpRequest> requests)
    {
        return requests
            .Select(request => new WalletRequestDto(
                request.Id,
                WalletRequestType.TopUp,
                request.Amount,
                request.Status,
                request.CreatedAt,
                request.RejectionReason));
    }

    private static IQueryable<WalletRequestDto> ProjectToDtos(IQueryable<WithdrawalRequest> requests)
    {
        return requests
            .Select(request => new WalletRequestDto(
                request.Id,
                WalletRequestType.Withdrawal,
                request.Amount,
                request.Status,
                request.CreatedAt,
                request.RejectionReason));
    }
}
