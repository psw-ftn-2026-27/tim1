using Shared.Domain.Exceptions;

namespace Social.Domain.Scrapbooks;

public sealed record ScrapbookSticker
{
    public StickerKind Kind { get; private init; }
    public Placement Placement { get; private init; }

    private ScrapbookSticker()
    {
        Placement = null!;
    }

    // P6
    public ScrapbookSticker(StickerKind kind, Placement placement)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("The chosen sticker does not exist.");
        }

        Kind = kind;
        Placement = placement;
    }
}
