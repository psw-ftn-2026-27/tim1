namespace Payment.Tests.Integration.Seeds;

internal static class PaymentSeed
{
    public static object[] All =>
    [
        .. WalletSeed.All, .. TopUpRequestSeed.All, .. WithdrawalRequestSeed.All,
        .. ProductSeed.All, .. PromotionSeed.All, .. ShoppingCartSeed.All, .. PurchaseSeed.All,
        .. GiftCardSeed.All, .. CouponSeed.All, .. WishlistSeed.All, .. ScratchRewardSeed.All,
        .. PremiumSubscriptionSeed.All, .. ScratchCardSeed.All
    ];
}
