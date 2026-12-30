using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.Scrapbooks;

/// <summary>
/// The book in which an explorer shows their postcards, notes and stickers to others. It is
/// created when the user first saves it, and it is always saved as a whole (P12).
/// </summary>
public sealed class Scrapbook : AggregateRoot
{
    public const int MaxItemsPerPage = 8;

    private readonly List<ScrapbookPostcard> _postcards = [];
    private readonly List<ScrapbookNote> _notes = [];
    private readonly List<ScrapbookSticker> _stickers = [];

    public Guid UserId { get; private set; }
    public IReadOnlyList<ScrapbookPostcard> Postcards => _postcards;
    public IReadOnlyList<ScrapbookNote> Notes => _notes;
    public IReadOnlyList<ScrapbookSticker> Stickers => _stickers;

    private Scrapbook() { }

    public Scrapbook(Guid userId)
        : base(Guid.NewGuid())
    {
        UserId = userId;
    }

    // P3, P4, P12
    public void Arrange(
        IReadOnlyList<ScrapbookPostcard> postcards,
        IReadOnlyList<ScrapbookNote> notes,
        IReadOnlyList<ScrapbookSticker> stickers,
        IReadOnlyCollection<Guid> ownedPostcardIds)
    {
        EnsurePagesAreNotOverfilled(postcards, notes, stickers);
        EnsurePostcardsAreOwnedAndUsedOnce(postcards, ownedPostcardIds);

        _postcards.Clear();
        _postcards.AddRange(postcards);
        _notes.Clear();
        _notes.AddRange(notes);
        _stickers.Clear();
        _stickers.AddRange(stickers);
    }

    private static void EnsurePagesAreNotOverfilled(
        IReadOnlyList<ScrapbookPostcard> postcards,
        IReadOnlyList<ScrapbookNote> notes,
        IReadOnlyList<ScrapbookSticker> stickers)
    {
        var isOverfilled = postcards.Select(postcard => postcard.Placement.Page)
            .Concat(notes.Select(note => note.Placement.Page))
            .Concat(stickers.Select(sticker => sticker.Placement.Page))
            .GroupBy(page => page)
            .Any(itemsOnPage => itemsOnPage.Count() > MaxItemsPerPage);
        if (isOverfilled)
        {
            throw new DomainException($"A scrapbook page can have at most {MaxItemsPerPage} items.");
        }
    }

    private static void EnsurePostcardsAreOwnedAndUsedOnce(
        IReadOnlyList<ScrapbookPostcard> postcards,
        IReadOnlyCollection<Guid> ownedPostcardIds)
    {
        var postcardIds = postcards.Select(postcard => postcard.PostcardId).ToList();
        if (postcardIds.Distinct().Count() != postcardIds.Count)
        {
            throw new DomainException("A postcard can be in the scrapbook only once.");
        }
        if (postcardIds.Except(ownedPostcardIds).Any())
        {
            throw new DomainException("Only your own postcards can be in your scrapbook.");
        }
    }
}
