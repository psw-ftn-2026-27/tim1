using Notifications.Contracts;
using Payment.Application.TopUpRequests;
using Payment.Application.Wallets;
using Payment.Application.WithdrawalRequests;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.WithdrawalRequests;
using Shared.Domain.Exceptions;

namespace Payment.Application.WalletRequestReview;

public sealed class WalletRequestReviewService
{
    private readonly IWalletRepository _walletRepository;
    private readonly ITopUpRequestRepository _topUpRequestRepository;
    private readonly IWithdrawalRequestRepository _withdrawalRequestRepository;
    private readonly WalletRequestRiskAssessor _riskAssessor;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public WalletRequestReviewService(
        IWalletRepository walletRepository,
        ITopUpRequestRepository topUpRequestRepository,
        IWithdrawalRequestRepository withdrawalRequestRepository,
        WalletRequestRiskAssessor riskAssessor,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _walletRepository = walletRepository;
        _topUpRequestRepository = topUpRequestRepository;
        _withdrawalRequestRepository = withdrawalRequestRepository;
        _riskAssessor = riskAssessor;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task ApproveTopUpAsync(Guid requestId, DecideRequestDto dto)
    {
        var request = await GetTopUpRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        var decision = await DecideAsync(request, wallet, dto.SeenLevel);

        request.Approve(decision);
        wallet.Deposit(request.Amount);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Dopuna odobrena",
            $"Tvoj novčanik je dopunjen sa {request.Amount:0.##} EC.", NotificationPriority.Normal);
    }

    public async Task RejectTopUpAsync(Guid requestId, RejectRequestDto dto)
    {
        var request = await GetTopUpRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        var decision = await DecideAsync(request, wallet, dto.SeenLevel);

        request.Reject(dto.Reason, decision);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Dopuna odbijena",
            $"Zahtev za dopunu od {request.Amount:0.##} EC je odbijen. Razlog: {dto.Reason}", NotificationPriority.High);
    }

    public async Task ApproveWithdrawalAsync(Guid requestId, DecideRequestDto dto)
    {
        var request = await GetWithdrawalRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        var decision = await DecideAsync(request, wallet, dto.SeenLevel);

        request.Approve(decision);
        wallet.PayOutReserved(request.Amount);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Isplata odobrena",
            $"Isplaćeno ti je {request.Amount:0.##} EC.", NotificationPriority.Normal);
    }

    public async Task RejectWithdrawalAsync(Guid requestId, RejectRequestDto dto)
    {
        var request = await GetWithdrawalRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        var decision = await DecideAsync(request, wallet, dto.SeenLevel);

        request.Reject(dto.Reason, decision);
        wallet.ReturnReserved(request.Amount);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Isplata odbijena",
            $"Zahtev za isplatu od {request.Amount:0.##} EC je odbijen, iznos je vraćen u novčanik. Razlog: {dto.Reason}",
            NotificationPriority.High);
    }

    // The risk is assessed again at the moment of deciding; the record is refused when the
    // level is not the one the administrator saw.
    private async Task<RequestDecision> DecideAsync(TopUpRequest request, Wallet wallet, RiskLevel seenLevel)
    {
        var topUps = await _topUpRequestRepository.GetByWalletsAsync([wallet.Id]);
        var withdrawals = await _withdrawalRequestRepository.GetByWalletsAsync([wallet.Id]);

        return RequestDecision.ByAdministrator(seenLevel, _riskAssessor.Assess(request, wallet, topUps, withdrawals));
    }

    private async Task<RequestDecision> DecideAsync(WithdrawalRequest request, Wallet wallet, RiskLevel seenLevel)
    {
        var topUps = await _topUpRequestRepository.GetByWalletsAsync([wallet.Id]);
        var withdrawals = await _withdrawalRequestRepository.GetByWalletsAsync([wallet.Id]);

        return RequestDecision.ByAdministrator(seenLevel, _riskAssessor.Assess(request, wallet, topUps, withdrawals));
    }

    // Sent after the save, so a failed notification does not undo the review.
    private Task NotifyOwnerAsync(Wallet wallet, string title, string text, NotificationPriority priority)
    {
        return _notificationsApi.SendAsync(new NotificationRequest(
            [wallet.OwnerId], NotificationType.Payment, title, text, Link: "/payment", Priority: priority));
    }

    private async Task<TopUpRequest> GetTopUpRequestAsync(Guid requestId)
    {
        var request = await _topUpRequestRepository.GetByIdAsync(requestId);
        if (request is null)
        {
            throw new NotFoundException($"Top-up request {requestId} does not exist.");
        }

        return request;
    }

    private async Task<WithdrawalRequest> GetWithdrawalRequestAsync(Guid requestId)
    {
        var request = await _withdrawalRequestRepository.GetByIdAsync(requestId);
        if (request is null)
        {
            throw new NotFoundException($"Withdrawal request {requestId} does not exist.");
        }

        return request;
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
}
