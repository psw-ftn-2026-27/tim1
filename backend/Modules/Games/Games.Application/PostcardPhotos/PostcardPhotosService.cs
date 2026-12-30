using Games.Application.Images;
using Games.Domain.Images;

namespace Games.Application.PostcardPhotos;

public sealed class PostcardPhotosService
{
    private readonly IImageRepository _images;
    private readonly IImageProcessor _processor;
    private readonly IImageStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public PostcardPhotosService(IImageRepository images, IImageProcessor processor, IImageStorage storage, IUnitOfWork unitOfWork)
    {
        _images = images;
        _processor = processor;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> UploadAsync(Guid ownerId, Stream file)
    {
        var processed = _processor.Process(file);
        var image = Image.ForPostcard(ownerId, processed.Width, processed.Height, processed.Content.Length);
        _images.Add(image);
        await _unitOfWork.SaveChangesAsync();
        await _storage.SaveAsync(image.StoredFileName, processed.Content);
        return image.Id;
    }
}
