using Games.Application.Postcards;
using Games.Domain.Postcards;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.Postcards;

internal sealed class PostcardReadRepository : IPostcardReadRepository
{
    private readonly GamesDbContext _dbContext;

    public PostcardReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PostcardDto?> GetOwnedAsync(Guid ownerId, Guid sessionId)
        => Project(OwnedPostcards(ownerId).Where(postcard => postcard.SessionId == sessionId)).SingleOrDefaultAsync();

    public Task<List<PostcardDto>> GetAllOwnedAsync(Guid ownerId)
        => Project(LatestFirst(OwnedPostcards(ownerId))).ToListAsync();

    public Task<Guid?> GetPhotoIdAsync(Guid ownerId, Guid postcardId)
        => OwnedPostcards(ownerId)
            .Where(postcard => postcard.Id == postcardId)
            .Select(postcard => postcard.PhotoId)
            .SingleOrDefaultAsync();

    public async Task<PageResult<PostcardDto>> GetAlbumAsync(Guid ownerId, int page, int pageSize)
    {
        var postcards = OwnedPostcards(ownerId);
        var totalCount = await postcards.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        if (skip >= totalCount)
        {
            return new PageResult<PostcardDto>([], totalCount);
        }

        var pageQuery = LatestFirst(postcards).Skip((int)skip).Take(pageSize);
        var items = await Project(pageQuery).ToListAsync();
        return new PageResult<PostcardDto>(items, totalCount);
    }

    private IQueryable<Postcard> OwnedPostcards(Guid ownerId)
        => _dbContext.Postcards.Where(postcard => postcard.OwnerId == ownerId);

    private static IQueryable<Postcard> LatestFirst(IQueryable<Postcard> postcards)
        => postcards.OrderByDescending(postcard => postcard.CompletedAt).ThenByDescending(postcard => postcard.Id);

    private static IQueryable<PostcardDto> Project(IQueryable<Postcard> postcards)
        => postcards.Select(postcard => new PostcardDto(
            postcard.Id, postcard.SessionId, postcard.TourId, postcard.TourName, postcard.CompletedAt, postcard.PhotoId,
            postcard.Crop.HorizontalOffset, postcard.Crop.VerticalOffset, postcard.Crop.Zoom, postcard.Message.Text,
            postcard.FrameDesign));
}
