using Games.Application.Images;
using Shared.Domain.Exceptions;

namespace Games.Application.PostcardPhotos;

public sealed class PostcardPhotosQueries
{
    private readonly IImageReadRepository _images;
    private readonly IImageStorage _storage;

    public PostcardPhotosQueries(IImageReadRepository images, IImageStorage storage)
    {
        _images = images;
        _storage = storage;
    }

    public async Task<ImageContentDto> GetAsync(Guid ownerId, Guid photoId)
    {
        var file = await _images.GetPostcardPhotoAsync(photoId, ownerId)
            ?? throw new NotFoundException("Fotografija nije dostupna.");
        return await _storage.ReadAsync(file.StoredFileName)
            ?? throw new NotFoundException("Fotografija nije dostupna.");
    }
}
