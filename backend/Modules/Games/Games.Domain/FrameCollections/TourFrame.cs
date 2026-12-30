namespace Games.Domain.FrameCollections;

public sealed class TourFrame
{
    public Guid TourId { get; private set; }

    internal TourFrame(Guid tourId)
    {
        TourId = tourId;
    }
}
