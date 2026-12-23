using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Wishlists;

namespace Payment.Infrastructure.Persistence.Wishlists;

internal static class WishlistConfiguration
{
    public static void ConfigureWishlists(this ModelBuilder modelBuilder)
    {
        ConfigureWishlist(modelBuilder.Entity<Wishlist>());
        ConfigureWishlistItem(modelBuilder.Entity<WishlistItem>());
    }

    private static void ConfigureWishlist(EntityTypeBuilder<Wishlist> builder)
    {
        builder.HasIndex(wishlist => wishlist.OwnerId).IsUnique();

        builder.HasMany(wishlist => wishlist.Items)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(wishlist => wishlist.Items).AutoInclude();
    }

    private static void ConfigureWishlistItem(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("WishlistItems");
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.RemovalReason).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(item => item.Reference, reference =>
        {
            reference.Property(entity => entity.EntityType).HasConversion<string>().HasMaxLength(20);
        });
        builder.Navigation(item => item.Reference).IsRequired();
    }
}
