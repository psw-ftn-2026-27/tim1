using Games.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Images;
using ContractPostcardFrame = Games.Contracts.PostcardFrame;

namespace Social.Application.PostcardViewing;

public sealed class PostcardViewingQueries
{
    private readonly IGamesApi _gamesApi;

    public PostcardViewingQueries(IGamesApi gamesApi)
    {
        _gamesApi = gamesApi;
    }

    // Games returns the latest completed tour first, which is the order of the album (P3).
    public async Task<List<MyPostcardDto>> GetMyPostcardsAsync(Guid userId)
    {
        var postcards = await _gamesApi.GetPostcardsAsync(userId);

        return postcards.Select(ToMyPostcard).ToList();
    }

    public async Task<ImageContentDto> GetMyPostcardPhotoAsync(Guid userId, Guid postcardId)
    {
        var photo = await _gamesApi.GetPostcardPhotoAsync(userId, postcardId)
            ?? throw new NotFoundException($"Photo of postcard {postcardId} is not available.");

        return new ImageContentDto(photo.Content, photo.ContentType);
    }

    private static MyPostcardDto ToMyPostcard(PostcardDto postcard)
    {
        return new MyPostcardDto(
            postcard.Id,
            postcard.SessionId,
            postcard.TourId,
            postcard.TourName,
            postcard.CompletedAt,
            postcard.HasPhoto,
            postcard.HorizontalOffset,
            postcard.VerticalOffset,
            postcard.Zoom,
            postcard.Message,
            ToOwnFrame(postcard.FrameDesign));
    }

    private static PostcardFrame? ToOwnFrame(ContractPostcardFrame? frame)
    {
        return frame switch
        {
            null => null,
            ContractPostcardFrame.Gilded => PostcardFrame.Gilded,
            ContractPostcardFrame.Botanical => PostcardFrame.Botanical,
            ContractPostcardFrame.Copper => PostcardFrame.Copper,
            ContractPostcardFrame.Walnut => PostcardFrame.Walnut,
            ContractPostcardFrame.Porcelain => PostcardFrame.Porcelain,
            ContractPostcardFrame.Airmail => PostcardFrame.Airmail,
            _ => throw new DomainException($"Postcard frame {frame} is not known to Social.")
        };
    }
}
