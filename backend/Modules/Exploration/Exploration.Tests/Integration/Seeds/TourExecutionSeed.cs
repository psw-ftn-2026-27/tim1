using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// The Trail* sessions all walk <see cref="TourSeed.PublishedThreePointTrail"/> for the tour
/// statistics. The sessions that statistics must leave out of an average are started first and
/// ended last, so their times span the others and an average that wrongly includes them differs.
/// </summary>
internal static class TourExecutionSeed
{
    public static readonly TourExecution ExplorersFreshBelgradeFortress;
    public static readonly TourExecution ExplorersHalfwayIronGate;
    public static readonly TourExecution ExplorersAllReachedLakeside;
    public static readonly TourExecution TrailActiveAtFirst;
    public static readonly TourExecution TrailAbandonedWithoutKeypoints;
    public static readonly TourExecution TrailAbandonedAfterFirst;
    public static readonly TourExecution TrailAbandonedAfterSecond;
    public static readonly TourExecution TrailAbandonedAgainAfterSecond;
    public static readonly TourExecution TrailAbandonedAtThirdOnly;
    public static readonly TourExecution TrailCompleted;
    public static readonly TourExecution TrailCompletedAgain;
    public static readonly TourExecution OrchardsCompleted;
    public static readonly TourExecution OrchardsCompletedAtSameTime;
    public static readonly TourExecution SecondExplorersTwoThirdsSoldTrail;
    public static readonly TourExecution ExplorersTwoThirdsSoldTrail;

    static TourExecutionSeed()
    {
        TrailActiveAtFirst = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailAbandonedWithoutKeypoints = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailAbandonedAfterFirst = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailAbandonedAfterSecond = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailAbandonedAgainAfterSecond = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailAbandonedAtThirdOnly = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);

        ExplorersFreshBelgradeFortress = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedBelgradeFortress.Id, new Coordinate(44.8150, 20.4600), true, []);

        ExplorersHalfwayIronGate = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedIronGate.Id, new Coordinate(44.5500, 22.0200), true, []);
        ExplorersHalfwayIronGate.CheckPosition(TourSeed.PublishedIronGate.Keypoints[0].Location, TourSeed.PublishedIronGate.Keypoints);

        ExplorersAllReachedLakeside = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedLakeside.Id, new Coordinate(45.2500, 19.8300), true, []);
        ExplorersAllReachedLakeside.CheckPosition(TourSeed.PublishedLakeside.Keypoints[0].Location, TourSeed.PublishedLakeside.Keypoints);
        ExplorersAllReachedLakeside.CheckPosition(TourSeed.PublishedLakeside.Keypoints[1].Location, TourSeed.PublishedLakeside.Keypoints);

        TrailActiveAtFirst.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAfterFirst.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAgainAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints);

        TrailCompleted = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailCompleted.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompleted.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompleted.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[2].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompleted.Complete([TourSeed.PublishedThreePointTrail.Keypoints[0], TourSeed.PublishedThreePointTrail.Keypoints[1]]);

        TrailCompletedAgain = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, []);
        TrailCompletedAgain.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompletedAgain.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompletedAgain.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[2].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompletedAgain.Complete(TourSeed.PublishedThreePointTrail.Keypoints);

        OrchardsCompleted = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.ArchivedOrchards.Id, new Coordinate(45.2510, 19.8360), true, []);
        OrchardsCompleted.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[0].Location, TourSeed.ArchivedOrchards.Keypoints);
        OrchardsCompleted.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[1].Location, TourSeed.ArchivedOrchards.Keypoints);
        OrchardsCompletedAtSameTime = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.ArchivedOrchards.Id, new Coordinate(45.2510, 19.8360), true, []);
        OrchardsCompletedAtSameTime.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[0].Location, TourSeed.ArchivedOrchards.Keypoints);
        OrchardsCompletedAtSameTime.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[1].Location, TourSeed.ArchivedOrchards.Keypoints);
        var orchardsCompletedAt = DateTime.UtcNow;
        OrchardsCompleted.Complete(TourSeed.ArchivedOrchards.Keypoints, orchardsCompletedAt);
        OrchardsCompletedAtSameTime.Complete(TourSeed.ArchivedOrchards.Keypoints, orchardsCompletedAt);

        TrailAbandonedAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAgainAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAtThirdOnly.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[2].Location, TourSeed.PublishedThreePointTrail.Keypoints);

        TrailAbandonedWithoutKeypoints.Abandon();
        TrailAbandonedAfterFirst.Abandon();
        TrailAbandonedAfterSecond.Abandon();
        TrailAbandonedAgainAfterSecond.Abandon();
        TrailAbandonedAtThirdOnly.Abandon();

        SecondExplorersTwoThirdsSoldTrail = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2500, 19.8300), true, []);
        SecondExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[0].Location, TourSeed.PublishedSoldTrail.Keypoints);
        SecondExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[1].Location, TourSeed.PublishedSoldTrail.Keypoints);

        ExplorersTwoThirdsSoldTrail = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2500, 19.8300), true, []);
        ExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[0].Location, TourSeed.PublishedSoldTrail.Keypoints);
        ExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[1].Location, TourSeed.PublishedSoldTrail.Keypoints);
    }

    public static TourExecution[] All =>
    [
        ExplorersFreshBelgradeFortress,
        ExplorersHalfwayIronGate,
        ExplorersAllReachedLakeside,
        TrailActiveAtFirst,
        TrailAbandonedWithoutKeypoints,
        TrailAbandonedAfterFirst,
        TrailAbandonedAfterSecond,
        TrailAbandonedAgainAfterSecond,
        TrailAbandonedAtThirdOnly,
        TrailCompleted,
        TrailCompletedAgain,
        OrchardsCompleted,
        OrchardsCompletedAtSameTime,
        SecondExplorersTwoThirdsSoldTrail,
        ExplorersTwoThirdsSoldTrail
    ];
}
