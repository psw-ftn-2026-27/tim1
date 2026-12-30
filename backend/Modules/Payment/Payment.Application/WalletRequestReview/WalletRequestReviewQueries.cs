using Identity.Contracts;
using Payment.Application.TopUpRequests;
using Payment.Application.Wallets;
using Payment.Application.WithdrawalRequests;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.WithdrawalRequests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.WalletRequestReview;

public sealed class WalletRequestReviewQueries
{
    private readonly IWalletReadRepository _walletReadRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly ITopUpRequestRepository _topUpRequestRepository;
    private readonly IWithdrawalRequestRepository _withdrawalRequestRepository;
    private readonly WalletRequestRiskAssessor _riskAssessor;
    private readonly SimilarRequestFinder _similarRequestFinder;
    private readonly IIdentityApi _identityApi;

    public WalletRequestReviewQueries(
        IWalletReadRepository walletReadRepository,
        IWalletRepository walletRepository,
        ITopUpRequestRepository topUpRequestRepository,
        IWithdrawalRequestRepository withdrawalRequestRepository,
        WalletRequestRiskAssessor riskAssessor,
        SimilarRequestFinder similarRequestFinder,
        IIdentityApi identityApi)
    {
        _walletReadRepository = walletReadRepository;
        _walletRepository = walletRepository;
        _topUpRequestRepository = topUpRequestRepository;
        _withdrawalRequestRepository = withdrawalRequestRepository;
        _riskAssessor = riskAssessor;
        _similarRequestFinder = similarRequestFinder;
        _identityApi = identityApi;
    }

    // The assessment of a waiting request is never stored, so it is worked out from the
    // aggregates every time. The whole list is assessed to be ordered, so it is not paged.
    public async Task<List<PendingRequestDto>> GetPendingRequestsAsync()
    {
        var pendingTopUps = await _topUpRequestRepository.GetPendingAsync();
        var pendingWithdrawals = await _withdrawalRequestRepository.GetPendingAsync();
        var walletIds = pendingTopUps.Select(request => request.WalletId)
            .Concat(pendingWithdrawals.Select(request => request.WalletId))
            .Distinct()
            .ToList();

        var wallets = (await _walletRepository.GetByIdsAsync(walletIds)).ToDictionary(wallet => wallet.Id);
        var allTopUps = await _topUpRequestRepository.GetByWalletsAsync(walletIds);
        var allWithdrawals = await _withdrawalRequestRepository.GetByWalletsAsync(walletIds);
        var names = await GetNamesAsync(wallets.Values.Select(wallet => wallet.OwnerId));

        var pending = new List<(PendingRequestDto Dto, RiskAssessment Assessment)>();
        foreach (var request in pendingTopUps)
        {
            var wallet = wallets[request.WalletId];
            var topUps = allTopUps.Where(other => other.WalletId == wallet.Id).ToList();
            var withdrawals = allWithdrawals.Where(other => other.WalletId == wallet.Id).ToList();
            var assessment = _riskAssessor.Assess(request, wallet, topUps, withdrawals);
            pending.Add((ToDto(request.Id, WalletRequestType.TopUp, request.Amount, request.CreatedAt, wallet, names,
                assessment, _riskAssessor.SummarizeHistory(wallet, topUps, withdrawals)), assessment));
        }

        foreach (var request in pendingWithdrawals)
        {
            var wallet = wallets[request.WalletId];
            var topUps = allTopUps.Where(other => other.WalletId == wallet.Id).ToList();
            var withdrawals = allWithdrawals.Where(other => other.WalletId == wallet.Id).ToList();
            var assessment = _riskAssessor.Assess(request, wallet, topUps, withdrawals);
            pending.Add((ToDto(request.Id, WalletRequestType.Withdrawal, request.Amount, request.CreatedAt, wallet, names,
                assessment, _riskAssessor.SummarizeHistory(wallet, topUps, withdrawals)), assessment));
        }

        // High, unknown, medium, low; unknown by the larger amount first, the rest by the higher
        // score, and the earlier request when the scores are equal.
        return [.. pending
            .OrderBy(item => RankOf(item.Assessment.Level))
            .ThenByDescending(item => item.Assessment.Level == RiskLevel.Unknown ? item.Dto.Amount : item.Assessment.Score)
            .ThenBy(item => item.Dto.CreatedAt)
            .Select(item => item.Dto)];
    }

    public async Task<PageResult<DecidedRequestDto>> GetDecidedRequestsAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var decided = await _walletReadRepository.GetDecidedRequestsAsync(page, pageSize);
        var names = await GetNamesAsync(decided.Items.Select(request => request.SubmitterId));

        return decided with
        {
            Items = [.. decided.Items.Select(request => request with { SubmitterName = NameOf(names, request.SubmitterId) })]
        };
    }

    // The assessment of the request under review is worked out here from the aggregates, never
    // received, so the similar requests follow the current risk. A request that is not waiting
    // anymore is not found.
    public async Task<List<SimilarRequestDto>> GetSimilarTopUpsAsync(Guid requestId)
    {
        var request = await _topUpRequestRepository.GetByIdAsync(requestId);
        if (request is null || request.Status != WalletRequestStatus.Pending)
        {
            throw new NotFoundException($"Pending top-up request {requestId} does not exist.");
        }

        var wallet = await GetWalletAsync(request.WalletId);
        var topUps = await _topUpRequestRepository.GetByWalletsAsync([wallet.Id]);
        var withdrawals = await _withdrawalRequestRepository.GetByWalletsAsync([wallet.Id]);
        var assessment = _riskAssessor.Assess(request, wallet, topUps, withdrawals);

        var resolved = await _topUpRequestRepository.GetLatestDecidedByAdministratorAsync();
        var similar = _similarRequestFinder.FindSimilarTopUps(assessment, resolved);

        var byId = resolved.ToDictionary(other => other.Id);
        return [.. similar.Select(item => ToDto(item, byId[item.RequestId].Amount, byId[item.RequestId].Status,
            byId[item.RequestId].RejectionReason, byId[item.RequestId].Decision!))];
    }

    public async Task<List<SimilarRequestDto>> GetSimilarWithdrawalsAsync(Guid requestId)
    {
        var request = await _withdrawalRequestRepository.GetByIdAsync(requestId);
        if (request is null || request.Status != WalletRequestStatus.Pending)
        {
            throw new NotFoundException($"Pending withdrawal request {requestId} does not exist.");
        }

        var wallet = await GetWalletAsync(request.WalletId);
        var topUps = await _topUpRequestRepository.GetByWalletsAsync([wallet.Id]);
        var withdrawals = await _withdrawalRequestRepository.GetByWalletsAsync([wallet.Id]);
        var assessment = _riskAssessor.Assess(request, wallet, topUps, withdrawals);

        var resolved = await _withdrawalRequestRepository.GetLatestDecidedByAdministratorAsync();
        var similar = _similarRequestFinder.FindSimilarWithdrawals(assessment, resolved);

        var byId = resolved.ToDictionary(other => other.Id);
        return [.. similar.Select(item => ToDto(item, byId[item.RequestId].Amount, byId[item.RequestId].Status,
            byId[item.RequestId].RejectionReason, byId[item.RequestId].Decision!))];
    }

    private async Task<Wallet> GetWalletAsync(Guid walletId)
    {
        var wallet = await _walletRepository.GetByIdAsync(walletId);
        if (wallet is null)
        {
            throw new NotFoundException($"Wallet {walletId} does not exist.");
        }

        return wallet;
    }

    // The reason of a rejection is what the administrator wrote; of an approval, the main reason
    // of the assessment stored with the decision.
    private static SimilarRequestDto ToDto(
        SimilarRequest similar,
        decimal amount,
        WalletRequestStatus status,
        string? rejectionReason,
        RequestDecision decision)
    {
        var reason = status == WalletRequestStatus.Rejected
            ? rejectionReason!
            : RiskAssessmentTexts.ToDto(decision.Assessment).MainReason;

        return new SimilarRequestDto(similar.RequestId, similar.Similarity, amount, status, reason, decision.DecidedAt);
    }

    private static int RankOf(RiskLevel level)
    {
        return level switch
        {
            RiskLevel.High => 0,
            RiskLevel.Unknown => 1,
            RiskLevel.Medium => 2,
            _ => 3
        };
    }

    private static PendingRequestDto ToDto(
        Guid id,
        WalletRequestType type,
        decimal amount,
        DateTime createdAt,
        Wallet wallet,
        Dictionary<Guid, string> names,
        RiskAssessment assessment,
        RequestHistory history)
    {
        return new PendingRequestDto(
            id,
            type,
            wallet.OwnerId,
            NameOf(names, wallet.OwnerId),
            amount,
            createdAt,
            RiskAssessmentTexts.ToDto(assessment),
            new RequestHistoryDto(
                history.ApprovedCount,
                history.RejectedCount,
                history.PendingCount,
                history.FirstTransactionAt,
                history.TotalToppedUp,
                history.TotalPaidOut,
                history.TotalEarned));
    }

    private async Task<Dictionary<Guid, string>> GetNamesAsync(IEnumerable<Guid> userIds)
    {
        var users = await _identityApi.GetUsersAsync([.. userIds.Distinct()]);
        return users.ToDictionary(user => user.Id, user => user.DisplayName);
    }

    // Empty when the account no longer exists; an ID is never shown in place of a name.
    private static string NameOf(Dictionary<Guid, string> names, Guid userId)
    {
        return names.GetValueOrDefault(userId, "");
    }
}
