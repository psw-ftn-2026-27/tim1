using Shared.Domain;

namespace Games.Application.Postcards;

public interface IPostcardReadRepository
{
    Task<PostcardDto?> GetOwnedAsync(Guid ownerId, Guid sessionId);
    Task<PageResult<PostcardDto>> GetAlbumAsync(Guid ownerId, int page, int pageSize);
}
