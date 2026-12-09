using Games.Application.Images;
using Games.Domain.Quests;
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

    public Task<ImageFileDto?> GetQuestReviewPhotoAsync(Guid questId, Guid photoId)
    {
        var reviewSteps = _dbContext.Quests
            .Where(quest => quest.Id == questId && (quest.Status == QuestStatus.SubmittedForReview
                || quest.Status == QuestStatus.Returned || quest.Status == QuestStatus.Published))
            .SelectMany(quest => quest.Steps)
            .Join(_dbContext.QuestLocationChallenges,
                step => step.ChallengeId, challenge => challenge.Id, (_, challenge) => challenge)
            .Where(challenge => challenge.QuestId == questId);

        return _dbContext.Images
            .Where(image => image.Id == photoId && image.QuestId == questId)
            .Where(image => reviewSteps.Any(challenge => challenge.PhotoId == image.Id))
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
