using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TastingLogs;

/// <summary>
/// Two tasted dishes of which the explorer chooses the better one. It waits for the choice, which
/// is made once and is final. The first entry is the one tasted earlier.
/// </summary>
public sealed class Comparison : Entity
{
    public Guid FirstEntryId { get; private set; }
    public Guid SecondEntryId { get; private set; }
    public Guid? WinnerEntryId { get; private set; }
    public DateTime? ChosenAt { get; private set; }
    public bool IsFinished => WinnerEntryId is not null;

    private Comparison() { }

    internal Comparison(Guid firstEntryId, Guid secondEntryId)
        : base(Guid.NewGuid())
    {
        FirstEntryId = firstEntryId;
        SecondEntryId = secondEntryId;
    }

    internal void Choose(Guid entryId, DateTime now)
    {
        if (entryId != FirstEntryId && entryId != SecondEntryId)
        {
            throw new DomainException("Možeš da izabereš samo jedno od dva ponuđena jela.");
        }

        WinnerEntryId = entryId;
        ChosenAt = now;
    }
}
