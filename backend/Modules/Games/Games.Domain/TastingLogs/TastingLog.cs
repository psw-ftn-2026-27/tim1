using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TastingLogs;

/// <summary>
/// What one explorer has tasted in one gastro challenge. Every tasting except the first one is
/// followed by a comparison with a dish tasted earlier, which has to be finished before the next tasting.
/// </summary>
public sealed class TastingLog : AggregateRoot
{
    public const int MinMinutesBetweenTastings = 30;

    private readonly List<Tasting> _tastings = [];
    private readonly List<Comparison> _comparisons = [];

    public Guid ChallengeId { get; private set; }
    public Guid ExplorerId { get; private set; }
    public IReadOnlyList<Tasting> Tastings => _tastings.AsReadOnly();
    public IReadOnlyList<Comparison> Comparisons => _comparisons.AsReadOnly();

    /// <summary>The comparison that waits for a choice, or null when there is none.</summary>
    public Comparison? PendingComparison => _comparisons.SingleOrDefault(comparison => !comparison.IsFinished);

    /// <summary>From when the next tasting is possible, or null before the first one.</summary>
    public DateTime? NextTastingAt => _tastings.Count == 0
        ? null
        : _tastings.Max(tasting => tasting.TastedAt).AddMinutes(MinMinutesBetweenTastings);

    private TastingLog() { }

    public TastingLog(Guid challengeId, Guid explorerId)
        : base(Guid.NewGuid())
    {
        ChallengeId = challengeId;
        ExplorerId = explorerId;
    }

    /// <summary>
    /// Records a tasting and, unless it is the first one, adds a comparison with a dish tasted earlier.
    /// The counts say in how many finished comparisons of all explorers each entry took part; an entry
    /// without a count took part in none.
    /// </summary>
    public void RecordTasting(Guid entryId, IReadOnlyDictionary<Guid, int> comparisonCounts, DateTime now)
    {
        if (_tastings.Any(tasting => tasting.EntryId == entryId))
        {
            throw new DomainException("Već je zabeleženo da si probao/la ovo jelo.");
        }
        if (PendingComparison is not null)
        {
            throw new DomainException("Prvo završi poređenje koje te čeka.");
        }
        if (now < NextTastingAt)
        {
            throw new DomainException($"Od poslednje probe nije prošlo {MinMinutesBetweenTastings} minuta.");
        }

        if (_tastings.Count > 0)
        {
            _comparisons.Add(new Comparison(ChooseOpponent(comparisonCounts), entryId));
        }
        _tastings.Add(new Tasting(entryId, now));
    }

    public void ChooseBetterDish(Guid entryId, DateTime now)
    {
        if (PendingComparison is null)
        {
            throw new DomainException("Nemaš poređenje koje čeka izbor.");
        }

        PendingComparison.Choose(entryId, now);
    }

    private Guid ChooseOpponent(IReadOnlyDictionary<Guid, int> comparisonCounts)
    {
        return _tastings
            .OrderBy(tasting => comparisonCounts.GetValueOrDefault(tasting.EntryId))
            .ThenBy(tasting => tasting.TastedAt)
            .First()
            .EntryId;
    }
}
