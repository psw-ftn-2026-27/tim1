using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.FrameCollections;

public sealed class FrameCollection : AggregateRoot
{
    private readonly List<TourFrame> _tourFrames = [];

    public Guid PlayerId { get; private set; }
    public IReadOnlyList<TourFrame> TourFrames => _tourFrames.AsReadOnly();

    private FrameCollection() { }

    public FrameCollection(Guid playerId) : base(Guid.NewGuid())
    {
        PlayerId = playerId;
    }

    public void UnlockTourFrame(Guid tourId)
    {
        if (!HasTourFrame(tourId))
        {
            _tourFrames.Add(new TourFrame(tourId));
        }
    }

    public void EnsureTourFrameUnlocked(Guid tourId)
    {
        if (!HasTourFrame(tourId))
        {
            throw new DomainException("Preuzmi nagradu za ovu turu da otključaš njen ram.");
        }
    }

    private bool HasTourFrame(Guid tourId) => _tourFrames.Any(frame => frame.TourId == tourId);
}
