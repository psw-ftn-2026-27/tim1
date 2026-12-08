using Notifications.Contracts;
using Payment.Application.TopUpRequests;
using Payment.Application.Wallets;
using Payment.Application.WithdrawalRequests;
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
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public WalletRequestReviewService(
        IWalletRepository walletRepository,
        ITopUpRequestRepository topUpRequestRepository,
        IWithdrawalRequestRepository withdrawalRequestRepository,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _walletRepository = walletRepository;
        _topUpRequestRepository = topUpRequestRepository;
        _withdrawalRequestRepository = withdrawalRequestRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task ApproveTopUpAsync(Guid requestId)
    {
        var request = await GetTopUpRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        request.Approve();
        wallet.Deposit(request.Amount);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Dopuna odobrena",
            $"Tvoj novčanik je dopunjen sa {request.Amount:0.##} EC.", NotificationPriority.Normal);
    }

    public async Task RejectTopUpAsync(Guid requestId, RejectRequestDto dto)
    {
        var request = await GetTopUpRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        request.Reject(dto.Reason);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Dopuna odbijena",
            $"Zahtev za dopunu od {request.Amount:0.##} EC je odbijen. Razlog: {dto.Reason}", NotificationPriority.High);
    }

    public async Task ApproveWithdrawalAsync(Guid requestId)
    {
        var request = await GetWithdrawalRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        request.Approve();
        wallet.PayOutReserved(request.Amount);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Isplata odobrena",
            $"Isplaćeno ti je {request.Amount:0.##} EC.", NotificationPriority.Normal);
    }

    public async Task RejectWithdrawalAsync(Guid requestId, RejectRequestDto dto)
    {
        var request = await GetWithdrawalRequestAsync(requestId);
        var wallet = await GetWalletAsync(request.WalletId);

        request.Reject(dto.Reason);
        wallet.ReturnReserved(request.Amount);
        await _unitOfWork.SaveChangesAsync();

        await NotifyOwnerAsync(wallet, "Isplata odbijena",
            $"Zahtev za isplatu od {request.Amount:0.##} EC je odbijen, iznos je vraćen u novčanik. Razlog: {dto.Reason}",
            NotificationPriority.High);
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
