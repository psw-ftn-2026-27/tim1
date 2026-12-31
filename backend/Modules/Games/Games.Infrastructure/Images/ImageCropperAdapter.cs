using Games.Application.Images;
using Games.Domain.GuessingRounds;
using Shared.Infrastructure.Images;
using SkiaSharp;

namespace Games.Infrastructure.Images;

/// <summary>
/// Implements Games' cropper port with the library the shared image processor also uses. The
/// part is enlarged to the size of the whole image, so every step takes the same space on a page.
/// </summary>
internal sealed class ImageCropperAdapter : IImageCropper
{
    private const int WebpQuality = 85;

    public ImageContentDto Crop(ImageContentDto image, PhotoCrop crop)
    {
        using var source = SKBitmap.Decode(image.Content);
        using var part = new SKBitmap();
        source.ExtractSubset(part, VisibleArea(source, crop));
        using var enlarged = part.Resize(source.Info, new SKSamplingOptions(SKFilterMode.Linear));
        using var encoded = enlarged.Encode(SKEncodedImageFormat.Webp, WebpQuality);

        return new ImageContentDto(encoded.ToArray(), ImageProcessor.ContentType);
    }

    // A crop near the edge is moved inside the photo, so it always shows the same share of it.
    private static SKRectI VisibleArea(SKBitmap source, PhotoCrop crop)
    {
        var width = Math.Max(1, (int)(source.Width * crop.Share));
        var height = Math.Max(1, (int)(source.Height * crop.Share));
        var left = Math.Clamp((int)(source.Width * crop.CenterX) - width / 2, 0, source.Width - width);
        var top = Math.Clamp((int)(source.Height * crop.CenterY) - height / 2, 0, source.Height - height);

        return new SKRectI(left, top, left + width, top + height);
    }
}
