using Games.Domain.PlayerExplorations;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

/// <summary>
/// The explorer stood at the old town hunt and discovered it and the square hunt. The conqueror
/// discovered all three old town challenges and solved them (see <see cref="ChallengeCompletionSeed"/>).
/// The wandering player discovered the three challenges across the river. Commands save positions
/// in Exploration, which Games' tests cannot reset, so only the wandering player's and new players'
/// positions are ever saved; the explorer and the conqueror never have one.
/// </summary>
internal static class PlayerExplorationSeed
{
    public static readonly Guid OldTownConqueror = DemoUsers.ThirdExplorer;
    public static readonly Guid WanderingPlayer = Guid.NewGuid();

    public static readonly PlayerExploration ExplorersOldTownExploration;
    public static readonly PlayerExploration ConquerorsOldTownExploration;
    public static readonly PlayerExploration WanderingPlayersFortressExploration;

    static PlayerExplorationSeed()
    {
        ExplorersOldTownExploration = new(WellKnownUsers.Explorer);
        ExplorersOldTownExploration.Discover(
            ExplorableChallengeSeed.OldTownHunt.Location, ExplorableChallengeSeed.All, DateTime.UtcNow.AddHours(-3));

        ConquerorsOldTownExploration = new(OldTownConqueror);
        ConquerorsOldTownExploration.Discover(
            ExplorableChallengeSeed.OldTownHunt.Location, ExplorableChallengeSeed.All, DateTime.UtcNow.AddHours(-6));
        ConquerorsOldTownExploration.Discover(
            ExplorableChallengeSeed.LandmarkWalk.Location, ExplorableChallengeSeed.All, DateTime.UtcNow.AddHours(-5));

        WanderingPlayersFortressExploration = new(WanderingPlayer);
        WanderingPlayersFortressExploration.Discover(
            ExplorableChallengeSeed.FortressYoga.Location, ExplorableChallengeSeed.All, DateTime.UtcNow.AddHours(-2));
    }

    public static PlayerExploration[] All =>
        [ExplorersOldTownExploration, ConquerorsOldTownExploration, WanderingPlayersFortressExploration];
}
