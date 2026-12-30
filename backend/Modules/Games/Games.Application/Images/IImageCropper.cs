using Games.Domain.GuessingRounds;

namespace Games.Application.Images;

/// <summary>Cuts a stored image. Implemented in Infrastructure, because it needs the image library.</summary>
public interface IImageCropper
{
    ImageContentDto Crop(ImageContentDto image, PhotoCrop crop);
}
