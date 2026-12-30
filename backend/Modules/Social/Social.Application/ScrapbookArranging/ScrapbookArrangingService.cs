using Games.Contracts;
using Social.Application.Scrapbooks;
using Social.Domain.Scrapbooks;

namespace Social.Application.ScrapbookArranging;

public sealed class ScrapbookArrangingService
{
    private readonly IScrapbookRepository _scrapbookRepository;
    private readonly IGamesApi _gamesApi;
    private readonly IUnitOfWork _unitOfWork;

    public ScrapbookArrangingService(
        IScrapbookRepository scrapbookRepository,
        IGamesApi gamesApi,
        IUnitOfWork unitOfWork)
    {
        _scrapbookRepository = scrapbookRepository;
        _gamesApi = gamesApi;
        _unitOfWork = unitOfWork;
    }

    // The first save creates the scrapbook, every next one replaces its whole content (P1, P12).
    public async Task ArrangeAsync(Guid userId, ScrapbookDto dto)
    {
        var ownedPostcards = await _gamesApi.GetPostcardsAsync(userId);
        var scrapbook = await _scrapbookRepository.GetByUserIdAsync(userId);
        if (scrapbook is null)
        {
            scrapbook = new Scrapbook(userId);
            _scrapbookRepository.Add(scrapbook);
        }

        scrapbook.Arrange(
            dto.Postcards.Select(postcard => new ScrapbookPostcard(postcard.PostcardId, ToPlacement(postcard.Placement))).ToList(),
            dto.Notes.Select(note => new ScrapbookNote(note.Text, note.Color, ToPlacement(note.Placement))).ToList(),
            dto.Stickers.Select(sticker => new ScrapbookSticker(sticker.Kind, ToPlacement(sticker.Placement))).ToList(),
            ownedPostcards.Select(postcard => postcard.Id).ToList());
        await _unitOfWork.SaveChangesAsync();
    }

    private static Placement ToPlacement(PlacementDto placement)
    {
        return new Placement(placement.Page, placement.X, placement.Y, placement.Tilt, placement.Layer);
    }
}
