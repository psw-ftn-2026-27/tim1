using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;

namespace Games.Tests.Integration.Seeds;

/// <summary>
/// Both old town areas hold the old town hunt, the square hunt and the landmark walk. The archived
/// one was archived a month ago, before any seeded challenge was solved, when only the old town hunt
/// and the square hunt were published: the landmark walk came later and does not count for it. The fortress draft holds
/// the three challenges across the river and overlaps no published area; the wider old town draft
/// holds the old town's three challenges but overlaps the published old town area.
/// </summary>
internal static class ExplorationAreaSeed
{
    public static readonly ExplorationArea ArchivedOldTownArea;
    public static readonly ExplorationArea PublishedOldTownArea;
    public static readonly ExplorationArea DraftFortressArea;
    public static readonly ExplorationArea DraftAreaOverlappingTheOldTown;

    static ExplorationAreaSeed()
    {
        ArchivedOldTownArea = new("Stari grad, prošla sezona", "Ulice starog grada iz prošle sezone.",
            new AreaBoundary(new Location(45.2545, 19.8430), 600));
        ArchivedOldTownArea.Publish(ExplorableChallengeSeed.All, []);
        ArchivedOldTownArea.Archive([ExplorableChallengeSeed.OldTownHunt, ExplorableChallengeSeed.SquareHunt],
            DateTime.UtcNow.AddDays(-30));

        PublishedOldTownArea = new("Stari grad", "Ulice i trgovi starog grada.",
            new AreaBoundary(new Location(45.2540, 19.8420), 800));
        PublishedOldTownArea.Publish(ExplorableChallengeSeed.All, []);

        DraftFortressArea = new("Petrovaradinska tvrđava", "Bedemi, kapije i sat na tvrđavi.",
            new AreaBoundary(new Location(45.2531, 19.8625), 300));

        DraftAreaOverlappingTheOldTown = new("Šire jezgro grada", "Stari grad sa okolnim ulicama.",
            new AreaBoundary(new Location(45.2530, 19.8400), 1000));
    }

    public static ExplorationArea[] All =>
        [ArchivedOldTownArea, PublishedOldTownArea, DraftFortressArea, DraftAreaOverlappingTheOldTown];
}
