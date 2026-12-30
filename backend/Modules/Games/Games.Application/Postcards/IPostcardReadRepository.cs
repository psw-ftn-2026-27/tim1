using Shared.Domain;

namespace Games.Application.Postcards;

public interface IPostcardReadRepository
{
    Task<PostcardDto?> GetOwnedAsync(Guid ownerId, Guid sessionId);
    Task<List<PostcardDto>> GetAllOwnedAsync(Guid ownerId);
    Task<Guid?> GetPhotoIdAsync(Guid ownerId, Guid postcardId);
    Task<PageResult<PostcardDto>> GetAlbumAsync(Guid ownerId, int page, int pageSize);
}
