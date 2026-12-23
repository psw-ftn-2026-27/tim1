using Games.Domain.ChallengeCompletions;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;

namespace Games.Tests.Integration.Seeds;

/// <summary>
/// The seeded published challenges that have a location, as exploration sees them. They are not
/// stored on their own: the area and exploration seeds are built from them, and tests derive
/// their expectations from them.
///
/// On the map: the old town hunt and the square hunt are about 60 m apart, the landmark walk about
/// 750 m south-west of them, and the fortress yoga, fortress gate and clock tower lie together
/// across the river, more than 1.2 km east of the old town.
/// </summary>
internal static class ExplorableChallengeSeed
{
    public static readonly ExplorableChallenge OldTownHunt = new(
        LocationChallengeSeed.PublishedOldTownHunt.Id,
        ChallengeType.Location,
        LocationChallengeSeed.PublishedOldTownHunt.StartLocation);

    public static readonly ExplorableChallenge SquareHunt = new(
        LocationChallengeSeed.PublishedSquareHunt.Id,
        ChallengeType.Location,
        LocationChallengeSeed.PublishedSquareHunt.StartLocation);

    public static readonly ExplorableChallenge LandmarkWalk = new(
        QuizSeed.PublishedLandmarkWalk.Id,
        ChallengeType.Quiz,
        new Location(QuizSeed.PublishedLandmarkWalk.Latitude!.Value, QuizSeed.PublishedLandmarkWalk.Longitude!.Value));

    public static readonly ExplorableChallenge FortressYoga = new(
        SocialChallengeSeed.PublishedFortressYoga.Id,
        ChallengeType.Social,
        new Location(SocialChallengeSeed.PublishedFortressYoga.Latitude, SocialChallengeSeed.PublishedFortressYoga.Longitude));

    public static readonly ExplorableChallenge FortressGate = new(
        QuizSeed.PublishedFortressGate.Id,
        ChallengeType.Quiz,
        new Location(QuizSeed.PublishedFortressGate.Latitude!.Value, QuizSeed.PublishedFortressGate.Longitude!.Value));

    public static readonly ExplorableChallenge ClockTower = new(
        QuizSeed.PublishedClockTower.Id,
        ChallengeType.Quiz,
        new Location(QuizSeed.PublishedClockTower.Latitude!.Value, QuizSeed.PublishedClockTower.Longitude!.Value));

    public static ExplorableChallenge[] All => [OldTownHunt, SquareHunt, LandmarkWalk, FortressYoga, FortressGate, ClockTower];
}
