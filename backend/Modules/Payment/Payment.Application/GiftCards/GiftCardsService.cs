using Identity.Contracts;
using Notifications.Contracts;
using Payment.Application.Wallets;
using Payment.Domain.GiftCards;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.GiftCards;

public sealed class GiftCardsService
{
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IIdentityApi _identityApi;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public GiftCardsService(
        IGiftCardRepository giftCardRepository,
        IWalletRepository walletRepository,
        IIdentityApi identityApi,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _giftCardRepository = giftCardRepository;
        _walletRepository = walletRepository;
        _identityApi = identityApi;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task PurchaseGiftCardAsync(Guid buyerId, PurchaseGiftCardDto dto)
    {
        var recipients = await _identityApi.GetUsersAsync([dto.RecipientId]);
        if (recipients.Count == 0)
        {
            throw new NotFoundException("The user you are buying the gift card for does not exist.");
        }

        var wallet = await _walletRepository.GetByOwnerAsync(buyerId);
        if (wallet is null)
        {
            wallet = new Wallet(buyerId);
            _walletRepository.Add(wallet);
        }

        wallet.PayForGiftCard(dto.Amount);
        _giftCardRepository.Add(new GiftCard(buyerId, dto.RecipientId, dto.Amount, dto.Message));
        await _unitOfWork.SaveChangesAsync();

        var buyers = await _identityApi.GetUsersAsync([buyerId]);
        var buyerName = buyers.FirstOrDefault()?.DisplayName ?? "Korisnik";
        await _notificationsApi.SendAsync(new NotificationRequest(
            [dto.RecipientId],
            NotificationType.Payment,
            "Dobio si poklon karticu",
            $"{buyerName} ti je poklonio karticu od {dto.Amount:0.##} EC.",
            Link: "/payment/gift-cards"));
    }
}
