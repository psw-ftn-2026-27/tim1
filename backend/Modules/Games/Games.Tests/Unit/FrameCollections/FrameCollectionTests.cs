using FluentAssertions;
using Games.Domain.FrameCollections;
using Xunit;

namespace Games.Tests.Unit.FrameCollections;

public class FrameCollectionTests
{
    [Fact]
    public void A_tour_frame_is_unlocked_only_once()
    {
        var collection = new FrameCollection(Guid.NewGuid());
        var tourId = Guid.NewGuid();
        collection.UnlockTourFrame(tourId);

        collection.UnlockTourFrame(tourId);

        collection.TourFrames.Should().ContainSingle(frame => frame.TourId == tourId);
    }
}
