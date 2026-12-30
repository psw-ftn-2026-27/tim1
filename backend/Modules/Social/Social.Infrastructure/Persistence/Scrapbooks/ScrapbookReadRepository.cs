using Microsoft.EntityFrameworkCore;
using Social.Application.Scrapbooks;
using Social.Domain.Scrapbooks;

namespace Social.Infrastructure.Persistence.Scrapbooks;

internal sealed class ScrapbookReadRepository : IScrapbookReadRepository
{
    private readonly SocialDbContext _dbContext;

    public ScrapbookReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The three JSON columns are read as they are and turned into DTOs in memory. Turning them
    // into DTOs in SQL would join the three lists and return every combination of their items.
    public async Task<ScrapbookDto?> GetLayoutAsync(Guid userId)
    {
        var layout = await _dbContext.Scrapbooks
            .AsNoTracking()
            .Where(scrapbook => scrapbook.UserId == userId)
            .Select(scrapbook => new { scrapbook.Postcards, scrapbook.Notes, scrapbook.Stickers })
            .FirstOrDefaultAsync();
        if (layout is null)
        {
            return null;
        }

        return new ScrapbookDto(
            layout.Postcards.Select(postcard => new ScrapbookPostcardDto(postcard.PostcardId, ToDto(postcard.Placement))).ToList(),
            layout.Notes.Select(note => new ScrapbookNoteDto(note.Text, note.Color, ToDto(note.Placement))).ToList(),
            layout.Stickers.Select(sticker => new ScrapbookStickerDto(sticker.Kind, ToDto(sticker.Placement))).ToList());
    }

    public Task<bool> ContainsPostcardAsync(Guid userId, Guid postcardId)
    {
        return _dbContext.Scrapbooks.AnyAsync(scrapbook => scrapbook.UserId == userId
            && scrapbook.Postcards.Any(postcard => postcard.PostcardId == postcardId));
    }

    private static PlacementDto ToDto(Placement placement)
    {
        return new PlacementDto(placement.Page, placement.X, placement.Y, placement.Tilt, placement.Layer);
    }
}
