using Games.Application.Images;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Images;

internal sealed class ImageReadRepository : IImageReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ImageReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ImageFileDto?> GetQuestPhotoAsync(Guid questId, Guid photoId, Guid authorId)
    {
        return _dbContext.Images
            .Where(image => image.Id == photoId && image.QuestId == questId)
            .Where(image => _dbContext.Quests.Any(quest => quest.Id == questId && quest.AuthorId == authorId))
            .Select(image => new ImageFileDto(image.StoredFileName))
            .FirstOrDefaultAsync();
    }

    public Task<ImageFileDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.Images
            .Where(image => image.Id == id && image.QuestId == null)
            .Select(image => new ImageFileDto(image.StoredFileName))
            .FirstOrDefaultAsync();
    }
}
