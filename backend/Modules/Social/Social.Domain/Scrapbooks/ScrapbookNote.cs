using Shared.Domain.Exceptions;

namespace Social.Domain.Scrapbooks;

public sealed record ScrapbookNote
{
    public const int TextMaxLength = 120;

    public string Text { get; private init; }
    public NoteColor Color { get; private init; }
    public Placement Placement { get; private init; }

    private ScrapbookNote()
    {
        Text = null!;
        Placement = null!;
    }

    // P5
    public ScrapbookNote(string text, NoteColor color, Placement placement)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("A note requires a text.");
        }
        var trimmed = text.Trim();
        if (trimmed.Length > TextMaxLength)
        {
            throw new DomainException($"A note can have at most {TextMaxLength} characters.");
        }
        if (!Enum.IsDefined(color))
        {
            throw new DomainException("The chosen note color does not exist.");
        }

        Text = trimmed;
        Color = color;
        Placement = placement;
    }
}
