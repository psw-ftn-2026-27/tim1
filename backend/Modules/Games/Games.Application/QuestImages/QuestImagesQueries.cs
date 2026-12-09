using Games.Application.Images;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestImages;

public sealed class QuestImagesQueries
{
    private readonly IImageReadRepository _images;
    private readonly IImageStorage _storage;

    public QuestImagesQueries(IImageReadRepository images, IImageStorage storage)
    {
        _images = images;
        _storage = storage;
    }

    public async Task<ImageContentDto> GetPhotoAsync(Guid questId, Guid photoId, Guid authorId)
    {
        var photo = await _images.GetQuestPhotoAsync(questId, photoId, authorId)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");

        return await _storage.ReadAsync(photo.StoredFileName)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");
    }
}
