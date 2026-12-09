using Exploration.Domain.UserPositions;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class UserPositionSeed
{
    // At the first keypoint of TourSeed.PublishedBelgradeFortress, so a position check there reaches it.
    public static readonly UserPosition ExplorersPosition = new(WellKnownUsers.Explorer, 44.8205, 20.4527);
}
