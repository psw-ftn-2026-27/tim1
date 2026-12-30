namespace Social.Application.Scrapbooks;

/// <summary>
/// The whole layout of a scrapbook, both as it is saved and as it is viewed. How the postcards
/// look is a separate request.
/// </summary>
public sealed record ScrapbookDto(
    List<ScrapbookPostcardDto> Postcards,
    List<ScrapbookNoteDto> Notes,
    List<ScrapbookStickerDto> Stickers);
