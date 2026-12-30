using Games.Application.Images;
using Games.Domain.Images;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Images;

internal sealed class ImageRepository : IImageRepository
{
    private readonly GamesDbContext _dbContext;

    public ImageRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Image?> GetByIdAsync(Guid id)
    {
        return _dbContext.Images.SingleOrDefaultAsync(image => image.Id == id);
    }

    public void Add(Image image)
    {
        _dbContext.Images.Add(image);
    }
}
