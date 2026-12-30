namespace Social.Domain.Scrapbooks;

/// <summary>
/// A postcard put in a scrapbook. Only its ID is kept, because its look always comes from
/// Games (P10).
/// </summary>
public sealed record ScrapbookPostcard
{
    public Guid PostcardId { get; private init; }
    public Placement Placement { get; private init; }

    private ScrapbookPostcard()
    {
        Placement = null!;
    }

    public ScrapbookPostcard(Guid postcardId, Placement placement)
    {
        PostcardId = postcardId;
        Placement = placement;
    }
}
