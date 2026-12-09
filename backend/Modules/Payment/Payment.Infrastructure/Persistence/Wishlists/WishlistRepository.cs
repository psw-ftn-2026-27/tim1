using Microsoft.EntityFrameworkCore;
using Payment.Application.Wishlists;
using Payment.Domain.Wishlists;

namespace Payment.Infrastructure.Persistence.Wishlists;

internal sealed class WishlistRepository : IWishlistRepository
{
    private readonly PaymentDbContext _dbContext;

    public WishlistRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Wishlist?> GetByOwnerAsync(Guid ownerId)
    {
        return _dbContext.Wishlists.FirstOrDefaultAsync(wishlist => wishlist.OwnerId == ownerId);
    }

    public void Add(Wishlist wishlist)
    {
        _dbContext.Wishlists.Add(wishlist);
    }
}
