namespace Games.Application.Images;

public interface IImageReadRepository
{
    Task<ImageFileDto?> GetByIdAsync(Guid id);
    Task<ImageFileDto?> GetPostcardPhotoAsync(Guid id, Guid ownerId);
    Task<ImageFileDto?> GetQuestStepPhotoAsync(Guid attemptId, Guid stepId, Guid photoId, Guid playerId);
    Task<ImageFileDto?> GetQuestReviewPhotoAsync(Guid questId, Guid photoId);
    Task<ImageFileDto?> GetQuestPhotoAsync(Guid questId, Guid photoId, Guid authorId);
    Task<ImageFileDto?> GetGastroChallengeEntryImageAsync(Guid challengeId, Guid imageId);
}
