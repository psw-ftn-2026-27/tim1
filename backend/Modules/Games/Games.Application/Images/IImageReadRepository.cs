namespace Games.Application.Images;

public interface IImageReadRepository
{
    Task<ImageFileDto?> GetByIdAsync(Guid id);
    Task<ImageFileDto?> GetQuestPhotoAsync(Guid questId, Guid photoId, Guid authorId);
}
