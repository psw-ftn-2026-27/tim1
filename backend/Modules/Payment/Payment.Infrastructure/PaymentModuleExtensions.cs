using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application;
using Payment.Application.Checkout;
using Payment.Application.Coupons;
using Payment.Application.DemandAnalytics;
using Payment.Application.GiftCards;
using Payment.Application.PremiumSubscriptions;
using Payment.Application.PremiumVerification;
using Payment.Application.ProductCatalog;
using Payment.Application.PurchaseVerification;
using Payment.Application.Products;
using Payment.Application.Promotions;
using Payment.Application.Purchases;
using Payment.Application.Receipts;
using Payment.Application.ScratchCards;
using Payment.Application.ScratchRewards;
using Payment.Application.ShoppingCarts;
using Payment.Application.TopUpRequests;
using Payment.Application.WalletFunding;
using Payment.Application.WalletRequestReview;
using Payment.Application.Wallets;
using Payment.Application.Wishlists;
using Payment.Application.WithdrawalRequests;
using Payment.Contracts;
using Payment.Domain.Coupons;
using Payment.Domain.Promotions;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Requests;
using Payment.Domain.ScratchCards;
using Payment.Domain.ScratchRewards;
using Payment.Infrastructure.Persistence;
using Payment.Infrastructure.Persistence.Coupons;
using Payment.Infrastructure.Persistence.GiftCards;
using Payment.Infrastructure.Persistence.PremiumSubscriptions;
using Payment.Infrastructure.Persistence.Products;
using Payment.Infrastructure.Persistence.Promotions;
using Payment.Infrastructure.Persistence.Purchases;
using Payment.Infrastructure.Persistence.Receipts;
using Payment.Infrastructure.Persistence.ScratchCards;
using Payment.Infrastructure.Persistence.ScratchRewards;
using Payment.Infrastructure.Persistence.ShoppingCarts;
using Payment.Infrastructure.Persistence.TopUpRequests;
using Payment.Infrastructure.Persistence.Wallets;
using Payment.Infrastructure.Persistence.Wishlists;
using Payment.Infrastructure.Persistence.WithdrawalRequests;
using Payment.Infrastructure.Receipts;
using Shared.Infrastructure;

namespace Payment.Infrastructure;

public static class PaymentModuleExtensions
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PaymentDbContext>(configuration, "payment");
        services.AddHostedService<PaymentModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<PaymentMapperProfile>());

        AddRepositories(services);
        AddDomainServices(services);
        AddScratchCalendar(services, configuration);
        AddUseCases(services);

        services.AddScoped<IPaymentApi, PaymentApi>();
        services.AddScoped<IReceiptSender, ReceiptEmailSender>();

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<PaymentDbContext>());
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IWalletReadRepository, WalletReadRepository>();
        services.AddScoped<ITopUpRequestRepository, TopUpRequestRepository>();
        services.AddScoped<IWithdrawalRequestRepository, WithdrawalRequestRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductReadRepository, ProductReadRepository>();
        services.AddScoped<IPromotionRepository, PromotionRepository>();
        services.AddScoped<IPromotionReadRepository, PromotionReadRepository>();
        services.AddScoped<IShoppingCartRepository, ShoppingCartRepository>();
        services.AddScoped<IShoppingCartReadRepository, ShoppingCartReadRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<IPurchaseReadRepository, PurchaseReadRepository>();
        services.AddScoped<IWishlistRepository, WishlistRepository>();
        services.AddScoped<IWishlistReadRepository, WishlistReadRepository>();
        services.AddScoped<IReceiptRepository, ReceiptRepository>();
        services.AddScoped<IGiftCardRepository, GiftCardRepository>();
        services.AddScoped<IGiftCardReadRepository, GiftCardReadRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<ICouponReadRepository, CouponReadRepository>();
        services.AddScoped<IScratchRewardRepository, ScratchRewardRepository>();
        services.AddScoped<IScratchRewardReadRepository, ScratchRewardReadRepository>();
        services.AddScoped<IScratchCardRepository, ScratchCardRepository>();
        services.AddScoped<IScratchCardReadRepository, ScratchCardReadRepository>();
        services.AddScoped<IPremiumSubscriptionRepository, PremiumSubscriptionRepository>();
    }

    private static void AddDomainServices(IServiceCollection services)
    {
        services.AddScoped<CartAddition>();
        services.AddScoped<WishlistAddition>();
        services.AddScoped<CartCheckout>();
        services.AddScoped<CartPricing>();
        services.AddScoped<CouponIssuance>();
        services.AddScoped<PromotionScheduling>();
        services.AddScoped<PromotionPricing>();
        services.AddScoped<DemandAdvisor>();
        services.AddScoped<WalletRequestRiskAssessor>();
        services.AddScoped<SimilarRequestFinder>();
        services.AddScoped<TopUpAutoApproval>();
        services.AddScoped<ScratchRewardOffering>();
        services.AddScoped<ScratchCardDraw>();
    }

    private static void AddScratchCalendar(IServiceCollection services, IConfiguration configuration)
    {
        var configured = configuration["Payment:ScratchDay"];
        var scratchDay = configured is null ? DayOfWeek.Monday : Enum.Parse<DayOfWeek>(configured, ignoreCase: true);
        services.AddSingleton(new ScratchCalendar(scratchDay));
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.AddScoped<WalletFundingService>();
        services.AddScoped<WalletFundingQueries>();
        services.AddScoped<GiftCardsService>();
        services.AddScoped<GiftCardsQueries>();
        services.AddScoped<WalletRequestReviewService>();
        services.AddScoped<WalletRequestReviewQueries>();
        services.AddScoped<ProductOffers>();
        services.AddScoped<ProductCatalogService>();
        services.AddScoped<ProductCatalogQueries>();
        services.AddScoped<ShoppingCartService>();
        services.AddScoped<ShoppingCartQueries>();
        services.AddScoped<WishlistService>();
        services.AddScoped<WishlistQueries>();
        services.AddScoped<CheckoutDiscounts>();
        services.AddScoped<CheckoutService>();
        services.AddScoped<CheckoutQueries>();
        services.AddScoped<PurchaseVerificationQueries>();
        services.AddScoped<CouponsService>();
        services.AddScoped<CouponsQueries>();
        services.AddScoped<PromotionsService>();
        services.AddScoped<PromotionsQueries>();
        services.AddScoped<DemandAnalyticsQueries>();
        services.AddScoped<ScratchRewardsService>();
        services.AddScoped<ScratchRewardsQueries>();
        services.AddScoped<ScratchCardsService>();
        services.AddScoped<ScratchCardsQueries>();
        services.AddScoped<PremiumSubscriptionsService>();
        services.AddScoped<PremiumSubscriptionsQueries>();
        services.AddScoped<PremiumVerificationQueries>();
    }
}
