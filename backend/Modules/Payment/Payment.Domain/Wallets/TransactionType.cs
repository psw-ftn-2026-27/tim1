namespace Payment.Domain.Wallets;

public enum TransactionType
{
    TopUp,
    Reservation,
    Payout,
    ReservationReturn,
    Purchase,
    Sale,
    GiftCardPurchase,
    SubscriptionPayment
}
