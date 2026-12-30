using Games.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Images;
using Social.Application.Postcards;
using Social.Application.Scrapbooks;

namespace Social.Application.ScrapbookViewing;

public sealed class ScrapbookViewingQueries
{
    private readonly IScrapbookReadRepository _scrapbookReadRepository;
    private readonly IGamesApi _gamesApi;

    public ScrapbookViewingQueries(IScrapbookReadRepository scrapbookReadRepository, IGamesApi gamesApi)
    {
        _scrapbookReadRepository = scrapbookReadRepository;
        _gamesApi = gamesApi;
    }

    /// <summary>Returns an empty scrapbook when the user has not saved one yet.</summary>
    public async Task<ScrapbookDto> GetScrapbookAsync(Guid userId)
    {
        return await _scrapbookReadRepository.GetLayoutAsync(userId) ?? new ScrapbookDto([], [], []);
    }

    // Games returns all of the owner's postcards, so those outside the scrapbook are left out here (P9).
    public async Task<List<VisiblePostcardDto>> GetPostcardsAsync(Guid userId)
    {
        var scrapbook = await GetScrapbookAsync(userId);
        var visiblePostcardIds = scrapbook.Postcards.Select(postcard => postcard.PostcardId).ToHashSet();
        var postcards = await _gamesApi.GetPostcardsAsync(userId);

        return postcards
            .Where(postcard => visiblePostcardIds.Contains(postcard.Id))
            .Select(ToVisiblePostcard)
            .ToList();
    }

    // P9: Games does not check who is asking, so the scrapbook is checked before the photo is read.
    public async Task<ImageContentDto> GetPostcardPhotoAsync(Guid userId, Guid postcardId)
    {
        if (!await _scrapbookReadRepository.ContainsPostcardAsync(userId, postcardId))
        {
            throw new NotFoundException($"Postcard {postcardId} is not in the scrapbook.");
        }

        var photo = await _gamesApi.GetPostcardPhotoAsync(userId, postcardId)
            ?? throw new NotFoundException($"Photo of postcard {postcardId} is not available.");

        return new ImageContentDto(photo.Content, photo.ContentType);
    }

    private static VisiblePostcardDto ToVisiblePostcard(PostcardDto postcard)
    {
        return new VisiblePostcardDto(
            postcard.Id,
            postcard.TourId,
            postcard.TourName,
            postcard.CompletedAt,
            postcard.HasPhoto,
            postcard.HorizontalOffset,
            postcard.VerticalOffset,
            postcard.Zoom,
            postcard.Message,
            PostcardFrameMapping.ToOwnFrame(postcard.FrameDesign));
    }
}
