using Games.Application.FrameCollections;
using Games.Domain.FrameCollections;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.FrameCollections;

internal sealed class FrameCollectionRepository : IFrameCollectionRepository
{
    private readonly GamesDbContext _dbContext;

    public FrameCollectionRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<FrameCollection?> GetByPlayerAsync(Guid playerId)
        => _dbContext.FrameCollections.SingleOrDefaultAsync(collection => collection.PlayerId == playerId);

    public void Add(FrameCollection collection) => _dbContext.FrameCollections.Add(collection);
}
