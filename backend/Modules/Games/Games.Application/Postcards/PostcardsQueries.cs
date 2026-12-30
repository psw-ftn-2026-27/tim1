using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.Postcards;

public sealed class PostcardsQueries
{
    private readonly IPostcardReadRepository _postcards;

    public PostcardsQueries(IPostcardReadRepository postcards)
    {
        _postcards = postcards;
    }

    public async Task<PostcardDto> GetAsync(Guid ownerId, Guid sessionId)
        => await _postcards.GetOwnedAsync(ownerId, sessionId)
           ?? throw new NotFoundException("Razglednica nije dostupna.");

    public Task<PageResult<PostcardDto>> GetAlbumAsync(Guid ownerId, int page, int pageSize)
        => _postcards.GetAlbumAsync(ownerId, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}
