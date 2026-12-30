namespace Games.Domain.TastingLogs;

/// <summary>That an explorer has tasted the dish of one entry, and when.</summary>
public sealed record Tasting
{
    public Guid EntryId { get; private init; }
    public DateTime TastedAt { get; private init; }

    private Tasting() { }

    internal Tasting(Guid entryId, DateTime tastedAt)
    {
        EntryId = entryId;
        TastedAt = tastedAt;
    }
}
