namespace Games.Application.Images;

public interface IImageReadRepository
{
    Task<ImageFileDto?> GetByIdAsync(Guid id);
    Task<ImageFileDto?> GetQuestReviewPhotoAsync(Guid questId, Guid photoId);
    Task<ImageFileDto?> GetQuestPhotoAsync(Guid questId, Guid photoId, Guid authorId);
}
