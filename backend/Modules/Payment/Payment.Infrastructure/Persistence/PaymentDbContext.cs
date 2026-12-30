using Microsoft.EntityFrameworkCore;
using Payment.Application;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.PremiumSubscriptions;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.Receipts;
using Payment.Domain.ScratchCards;
using Payment.Domain.ScratchRewards;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.Wishlists;
using Payment.Domain.WithdrawalRequests;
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

namespace Payment.Infrastructure.Persistence;

internal sealed class PaymentDbContext : DbContext, IUnitOfWork
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<ShoppingCart> ShoppingCarts => Set<ShoppingCart>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<TopUpRequest> TopUpRequests => Set<TopUpRequest>();
    public DbSet<WithdrawalRequest> WithdrawalRequests => Set<WithdrawalRequest>();

    public DbSet<GiftCard> GiftCards => Set<GiftCard>();
    public DbSet<ScratchReward> ScratchRewards => Set<ScratchReward>();
    public DbSet<ScratchCard> ScratchCards => Set<ScratchCard>();
    public DbSet<PremiumSubscription> PremiumSubscriptions => Set<PremiumSubscription>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("payment");
        builder.ConfigureWallets();
        builder.ConfigureProducts();
        builder.ConfigurePromotions();
        builder.ConfigureShoppingCarts();
        builder.ConfigurePurchases();
        builder.ConfigureWishlists();
        builder.ConfigureReceipts();
        builder.ConfigureCoupons();
        builder.ConfigureTopUpRequests();
        builder.ConfigureWithdrawalRequests();
        builder.ConfigureGiftCards();
        builder.ConfigureScratchRewards();
        builder.ConfigureScratchCards();
        builder.ConfigurePremiumSubscriptions();
    }
}
