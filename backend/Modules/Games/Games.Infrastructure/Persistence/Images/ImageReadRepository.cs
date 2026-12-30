using Games.Application.Images;
using Games.Domain.QuestAttempts;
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

    public Task<ImageFileDto?> GetQuestStepPhotoAsync(Guid attemptId, Guid stepId, Guid photoId, Guid playerId)
    {
        var unlockedStep = _dbContext.QuestAttempts
            .Where(attempt => attempt.Id == attemptId && attempt.PlayerId == playerId
                && attempt.Status == QuestAttemptStatus.Active)
            .SelectMany(attempt => attempt.Steps
                .Where(step => step.Id == stepId && step.Kind == QuestAttemptStepKind.Location
                    && step.UnlockedAt != null && step.CompletedAt == null),
                (attempt, step) => new { attempt.QuestId, step.ContentId });

        var currentClue = unlockedStep.Join(_dbContext.QuestLocationChallenges,
            step => new { step.QuestId, Id = step.ContentId },
            challenge => new { challenge.QuestId, challenge.Id }, (_, challenge) => challenge);

        return _dbContext.Images
            .Where(image => image.Id == photoId)
            .Where(image => currentClue.Any(challenge => challenge.PhotoId == image.Id && challenge.QuestId == image.QuestId))
            .Select(image => new ImageFileDto(image.StoredFileName))
            .SingleOrDefaultAsync();
    }

    public Task<ImageFileDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.Images
            .Where(image => image.Id == id && image.QuestId == null && image.PostcardOwnerId == null)
            .Select(image => new ImageFileDto(image.StoredFileName))
            .FirstOrDefaultAsync();
    }

    public Task<ImageFileDto?> GetGastroChallengeEntryImageAsync(Guid challengeId, Guid imageId)
    {
        return _dbContext.Images
            .Where(image => image.Id == imageId)
            .Where(image => _dbContext.GastroChallenges.Any(challenge => challenge.Id == challengeId
                && challenge.Entries.Any(entry => entry.ImageId == image.Id)))
            .Select(image => new ImageFileDto(image.StoredFileName))
            .SingleOrDefaultAsync();
    }

    public Task<ImageFileDto?> GetPostcardPhotoAsync(Guid id, Guid ownerId)
    {
        return _dbContext.Images
            .Where(image => image.Id == id && image.PostcardOwnerId == ownerId)
            .Select(image => new ImageFileDto(image.StoredFileName))
            .SingleOrDefaultAsync();
    }
}
