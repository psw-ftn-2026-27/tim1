using Games.Domain.FrameCollections;

namespace Games.Application.FrameCollections;

public interface IFrameCollectionRepository
{
    Task<FrameCollection?> GetByPlayerAsync(Guid playerId);
    void Add(FrameCollection collection);
}
