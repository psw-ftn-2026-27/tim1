using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourExecutionSeed
{
    public static readonly TourExecution ExplorersFreshBelgradeFortress;
    public static readonly TourExecution ExplorersHalfwayIronGate;
    public static readonly TourExecution ExplorersAllReachedLakeside;
    public static readonly TourExecution SecondExplorersTwoThirdsSoldTrail;

    static TourExecutionSeed()
    {
        ExplorersFreshBelgradeFortress = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedBelgradeFortress.Id, new Coordinate(44.8150, 20.4600), true, []);

        ExplorersHalfwayIronGate = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedIronGate.Id, new Coordinate(44.5500, 22.0200), true, []);
        ExplorersHalfwayIronGate.CheckPosition(TourSeed.PublishedIronGate.Keypoints[0].Location, TourSeed.PublishedIronGate.Keypoints);

        ExplorersAllReachedLakeside = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedLakeside.Id, new Coordinate(45.2500, 19.8300), true, []);
        ExplorersAllReachedLakeside.CheckPosition(TourSeed.PublishedLakeside.Keypoints[0].Location, TourSeed.PublishedLakeside.Keypoints);
        ExplorersAllReachedLakeside.CheckPosition(TourSeed.PublishedLakeside.Keypoints[1].Location, TourSeed.PublishedLakeside.Keypoints);

        SecondExplorersTwoThirdsSoldTrail = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2500, 19.8300), true, []);
        SecondExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[0].Location, TourSeed.PublishedSoldTrail.Keypoints);
        SecondExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[1].Location, TourSeed.PublishedSoldTrail.Keypoints);
    }

    public static TourExecution[] All => [ExplorersFreshBelgradeFortress, ExplorersHalfwayIronGate, ExplorersAllReachedLakeside, SecondExplorersTwoThirdsSoldTrail];
}
