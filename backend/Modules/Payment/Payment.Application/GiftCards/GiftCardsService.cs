using Identity.Contracts;
using Notifications.Contracts;
using Payment.Application.Receipts;
using Payment.Application.Wallets;
using Payment.Domain.GiftCards;
using Payment.Domain.Receipts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.GiftCards;

public sealed class GiftCardsService
{
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IReceiptRepository _receiptRepository;
    private readonly IReceiptSender _receiptSender;
    private readonly IIdentityApi _identityApi;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public GiftCardsService(
        IGiftCardRepository giftCardRepository,
        IWalletRepository walletRepository,
        IReceiptRepository receiptRepository,
        IReceiptSender receiptSender,
        IIdentityApi identityApi,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _giftCardRepository = giftCardRepository;
        _walletRepository = walletRepository;
        _receiptRepository = receiptRepository;
        _receiptSender = receiptSender;
        _identityApi = identityApi;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    /// <summary>
    /// Buys a gift card from the buyer's wallet. Its receipt is saved with the card and mailed to
    /// the buyer only after the save, so a refused purchase sends nothing.
    /// </summary>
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
        var giftCard = new GiftCard(buyerId, dto.RecipientId, dto.Amount, dto.Message);
        _giftCardRepository.Add(giftCard);
        var receipt = new Receipt(
            buyerId,
            giftCard.CreatedAt,
            [new ReceiptLine(null, $"Poklon kartica za {recipients[0].DisplayName}", giftCard.Amount, giftCard.Amount)],
            couponCode: null,
            couponDiscount: 0,
            giftCardAmount: 0,
            walletAmount: giftCard.Amount);
        _receiptRepository.Add(receipt);
        await _unitOfWork.SaveChangesAsync();

        var buyerEmail = await _identityApi.GetEmailAsync(buyerId);
        if (buyerEmail is not null)
        {
            _receiptSender.Send(receipt, buyerEmail);
        }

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
