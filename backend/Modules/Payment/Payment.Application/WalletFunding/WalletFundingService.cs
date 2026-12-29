using Notifications.Contracts;
using Payment.Application.TopUpRequests;
using Payment.Application.Wallets;
using Payment.Application.WithdrawalRequests;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.WithdrawalRequests;
using Shared.Domain.Exceptions;

namespace Payment.Application.WalletFunding;

public sealed class WalletFundingService
{
    private readonly IWalletRepository _walletRepository;
    private readonly ITopUpRequestRepository _topUpRequestRepository;
    private readonly IWithdrawalRequestRepository _withdrawalRequestRepository;
    private readonly WalletRequestRiskAssessor _riskAssessor;
    private readonly TopUpAutoApproval _autoApproval;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public WalletFundingService(
        IWalletRepository walletRepository,
        ITopUpRequestRepository topUpRequestRepository,
        IWithdrawalRequestRepository withdrawalRequestRepository,
        WalletRequestRiskAssessor riskAssessor,
        TopUpAutoApproval autoApproval,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _walletRepository = walletRepository;
        _topUpRequestRepository = topUpRequestRepository;
        _withdrawalRequestRepository = withdrawalRequestRepository;
        _riskAssessor = riskAssessor;
        _autoApproval = autoApproval;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task<TopUpOutcomeDto> RequestTopUpAsync(Guid ownerId, RequestTopUpDto dto)
    {
        var wallet = await _walletRepository.GetByOwnerAsync(ownerId);
        if (wallet is null)
        {
            wallet = new Wallet(ownerId);
            _walletRepository.Add(wallet);
        }

        var earlierTopUps = await _topUpRequestRepository.GetByWalletsAsync([wallet.Id]);
        var earlierWithdrawals = await _withdrawalRequestRepository.GetByWalletsAsync([wallet.Id]);

        var request = new TopUpRequest(wallet.Id, dto.Amount);
        var assessment = _riskAssessor.Assess(request, wallet, earlierTopUps, earlierWithdrawals);
        var now = DateTime.UtcNow;

        if (_autoApproval.CanApprove(request, assessment, wallet, earlierTopUps, now))
        {
            request.Approve(RequestDecision.BySystem(assessment, now));
            wallet.Deposit(request.Amount);
        }

        _topUpRequestRepository.Add(request);
        await _unitOfWork.SaveChangesAsync();

        // Sent after the save, so a failed notification does not undo the top-up.
        if (request.Status == WalletRequestStatus.Approved)
        {
            await _notificationsApi.SendAsync(new NotificationRequest(
                [wallet.OwnerId], NotificationType.Payment, "Dopuna odobrena",
                $"Tvoj novčanik je dopunjen sa {request.Amount:0.##} EC.", Link: "/payment", Priority: NotificationPriority.Normal));
        }

        return new TopUpOutcomeDto(request.Status);
    }

    public async Task RequestWithdrawalAsync(Guid ownerId, RequestWithdrawalDto dto)
    {
        var wallet = await _walletRepository.GetByOwnerAsync(ownerId);
        if (wallet is null)
        {
            throw new NotFoundException($"Wallet of owner {ownerId} does not exist.");
        }

        wallet.ReserveForWithdrawal(dto.Amount);
        _withdrawalRequestRepository.Add(new WithdrawalRequest(wallet.Id, dto.Amount));
        await _unitOfWork.SaveChangesAsync();
    }
}
