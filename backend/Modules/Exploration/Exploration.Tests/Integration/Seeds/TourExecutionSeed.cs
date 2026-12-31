using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// The Trail* sessions all walk <see cref="TourSeed.PublishedThreePointTrail"/> for the tour
/// statistics. The sessions that statistics must leave out of an average are started first and
/// ended last, so their times span the others and an average that wrongly includes them differs.
/// The two ended sessions on <see cref="TourSeed.PublishedSoldTrail"/> cross each other: the
/// abandoned one starts first and ends last. The two active sessions of that tour are made between
/// their ends, because the database keeps microseconds and closer ends could be stored as equal.
/// </summary>
internal static class TourExecutionSeed
{
    public static readonly TourExecution ExplorersFreshBelgradeFortress;
    public static readonly TourExecution ExplorersAbandonedBelgradeFortress;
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
    public static readonly TourExecution SoldTrailAbandonedAtFirst;
    public static readonly TourExecution SoldTrailCompleted;
    public static readonly TourExecution SecondExplorersVenueTrailAtFirst;

    static TourExecutionSeed()
    {
        TrailActiveAtFirst = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedWithoutKeypoints = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAfterFirst = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAfterSecond = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAgainAfterSecond = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailAbandonedAtThirdOnly = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);

        ExplorersFreshBelgradeFortress = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedBelgradeFortress.Id, new Coordinate(44.8150, 20.4600), true, [], TourSeed.PublishedBelgradeFortress.Keypoints);

        ExplorersAbandonedBelgradeFortress = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedBelgradeFortress.Id, new Coordinate(44.8150, 20.4600), true, [], TourSeed.PublishedBelgradeFortress.Keypoints);
        ExplorersAbandonedBelgradeFortress.Abandon();

        ExplorersHalfwayIronGate = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedIronGate.Id, new Coordinate(44.5500, 22.0200), true, [], TourSeed.PublishedIronGate.Keypoints);
        ExplorersHalfwayIronGate.CheckPosition(TourSeed.PublishedIronGate.Keypoints[0].Location, TourSeed.PublishedIronGate.Keypoints, TourSeed.PublishedIronGate.Storypoints);

        ExplorersAllReachedLakeside = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedLakeside.Id, new Coordinate(45.2500, 19.8300), true, [], TourSeed.PublishedLakeside.Keypoints);
        ExplorersAllReachedLakeside.CheckPosition(TourSeed.PublishedLakeside.Keypoints[0].Location, TourSeed.PublishedLakeside.Keypoints, TourSeed.PublishedLakeside.Storypoints);
        ExplorersAllReachedLakeside.CheckPosition(TourSeed.PublishedLakeside.Keypoints[1].Location, TourSeed.PublishedLakeside.Keypoints, TourSeed.PublishedLakeside.Storypoints);

        TrailActiveAtFirst.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailAbandonedAfterFirst.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailAbandonedAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailAbandonedAgainAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);

        TrailCompleted = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompleted.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailCompleted.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailCompleted.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[2].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailCompleted.Complete([TourSeed.PublishedThreePointTrail.Keypoints[0], TourSeed.PublishedThreePointTrail.Keypoints[1]]);

        TrailCompletedAgain = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedThreePointTrail.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.PublishedThreePointTrail.Keypoints);
        TrailCompletedAgain.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[0].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailCompletedAgain.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailCompletedAgain.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[2].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailCompletedAgain.Complete(TourSeed.PublishedThreePointTrail.Keypoints);

        OrchardsCompleted = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.ArchivedOrchards.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.ArchivedOrchards.Keypoints);
        OrchardsCompleted.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[0].Location, TourSeed.ArchivedOrchards.Keypoints, TourSeed.ArchivedOrchards.Storypoints);
        OrchardsCompleted.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[1].Location, TourSeed.ArchivedOrchards.Keypoints, TourSeed.ArchivedOrchards.Storypoints);
        OrchardsCompletedAtSameTime = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.ArchivedOrchards.Id, new Coordinate(45.2510, 19.8360), true, [], TourSeed.ArchivedOrchards.Keypoints);
        OrchardsCompletedAtSameTime.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[0].Location, TourSeed.ArchivedOrchards.Keypoints, TourSeed.ArchivedOrchards.Storypoints);
        OrchardsCompletedAtSameTime.CheckPosition(TourSeed.ArchivedOrchards.Keypoints[1].Location, TourSeed.ArchivedOrchards.Keypoints, TourSeed.ArchivedOrchards.Storypoints);
        var orchardsCompletedAt = DateTime.UtcNow;
        OrchardsCompleted.Complete(TourSeed.ArchivedOrchards.Keypoints, orchardsCompletedAt);
        OrchardsCompletedAtSameTime.Complete(TourSeed.ArchivedOrchards.Keypoints, orchardsCompletedAt);

        TrailAbandonedAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        TrailAbandonedAgainAfterSecond.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[1].Location, TourSeed.PublishedThreePointTrail.Keypoints, TourSeed.PublishedThreePointTrail.Storypoints);
        // Sessions from before keypoints counted in order can lack an earlier one. Giving only the
        // third keypoint makes such a session, so statistics are still tested with a gap.
        TrailAbandonedAtThirdOnly.CheckPosition(TourSeed.PublishedThreePointTrail.Keypoints[2].Location, [TourSeed.PublishedThreePointTrail.Keypoints[2]], TourSeed.PublishedThreePointTrail.Storypoints);

        TrailAbandonedWithoutKeypoints.Abandon();
        TrailAbandonedAfterFirst.Abandon();
        TrailAbandonedAfterSecond.Abandon();
        TrailAbandonedAgainAfterSecond.Abandon();
        TrailAbandonedAtThirdOnly.Abandon();

        SoldTrailAbandonedAtFirst = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2490, 19.8300), true, [], TourSeed.PublishedSoldTrail.Keypoints);
        SoldTrailCompleted = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2490, 19.8300), true, [], TourSeed.PublishedSoldTrail.Keypoints);
        SoldTrailCompleted.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[0].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SoldTrailCompleted.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[1].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SoldTrailCompleted.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[2].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SoldTrailCompleted.Complete(TourSeed.PublishedSoldTrail.Keypoints);

        SecondExplorersTwoThirdsSoldTrail = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2500, 19.8300), true, [], TourSeed.PublishedSoldTrail.Keypoints);
        SecondExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[0].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SecondExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[1].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);

        ExplorersTwoThirdsSoldTrail = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourSeed.PublishedSoldTrail.Id, new Coordinate(45.2500, 19.8300), true, [], TourSeed.PublishedSoldTrail.Keypoints);
        ExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[0].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        ExplorersTwoThirdsSoldTrail.CheckPosition(TourSeed.PublishedSoldTrail.Keypoints[1].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);

        // On the way to the first keypoint, then the two storypoints at it in the opposite of their order on the tour.
        SoldTrailAbandonedAtFirst.CheckPosition(TourSeed.PublishedSoldTrail.Storypoints[4].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SoldTrailAbandonedAtFirst.CheckPosition(TourSeed.PublishedSoldTrail.Storypoints[3].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SoldTrailAbandonedAtFirst.CheckPosition(TourSeed.PublishedSoldTrail.Storypoints[2].Location, TourSeed.PublishedSoldTrail.Keypoints, TourSeed.PublishedSoldTrail.Storypoints);
        SoldTrailAbandonedAtFirst.Abandon();

        SecondExplorersVenueTrailAtFirst = new TourExecutionStarter().Start(WellKnownUsers.SecondExplorer, TourSeed.PublishedVenueTrail.Id, new Coordinate(44.8170, 20.4650), true, [], TourSeed.PublishedVenueTrail.Keypoints);
        SecondExplorersVenueTrailAtFirst.CheckPosition(TourSeed.PublishedVenueTrail.Keypoints[0].Location, TourSeed.PublishedVenueTrail.Keypoints, TourSeed.PublishedVenueTrail.Storypoints);
    }

    public static TourExecution[] All =>
    [
        ExplorersFreshBelgradeFortress,
        ExplorersAbandonedBelgradeFortress,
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
        ExplorersTwoThirdsSoldTrail,
        SoldTrailAbandonedAtFirst,
        SoldTrailCompleted,
        SecondExplorersVenueTrailAtFirst
    ];
}
