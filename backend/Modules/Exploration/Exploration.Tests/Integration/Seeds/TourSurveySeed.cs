using Exploration.Domain.Tours;
using Exploration.Domain.TourSurveys;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourSurveySeed
{
    public static readonly TourSurvey ExplorersPublishedSurvey;
    public static readonly TourSurvey ExplorersClosedSurvey;
    public static readonly TourSurvey ExplorersDeletedSurvey;
    public static readonly TourSurvey SecondExplorersPublishedSurvey;
    public static readonly TourSurvey SecondExplorersClosedSurvey;
    public static readonly TourSurvey ExplorersAnsweredSurvey;

    static TourSurveySeed()
    {
        ExplorersPublishedSurvey = new TourSurvey(WellKnownUsers.Explorer, "Planinske ture", "Da li biste išli na ture u planini?");

        ExplorersClosedSurvey = new TourSurvey(WellKnownUsers.Explorer, "Gradske ture", "Koje gradske ture vas zanimaju?");
        ExplorersClosedSurvey.Close();

        ExplorersDeletedSurvey = new TourSurvey(WellKnownUsers.Explorer, "Stari upitnik", "Upitnik koji je autor obrisao.");
        ExplorersDeletedSurvey.Close();
        ExplorersDeletedSurvey.Delete();

        SecondExplorersPublishedSurvey = new TourSurvey(WellKnownUsers.SecondExplorer, "Biciklističke ture", "Koliko dugu biciklističku turu želite?");

        SecondExplorersClosedSurvey = new TourSurvey(WellKnownUsers.SecondExplorer, "Vinske ture", "Da li vas zanimaju vinske ture?");
        SecondExplorersClosedSurvey.Close();

        ExplorersAnsweredSurvey = new TourSurvey(WellKnownUsers.Explorer, "Jezerske ture", "Koje jezerske ture vas zanimaju?");
        ExplorersAnsweredSurvey.AddResponse(WellKnownUsers.SecondExplorer, [TourDifficulty.Easy], ["jezero"], new Coordinate(44.8, 20.4), TransportMode.Bicycle);
        ExplorersAnsweredSurvey.AddResponse(WellKnownUsers.Administrator, [TourDifficulty.Hard], ["planina"], new Coordinate(43.3, 21.9), null);
    }

    public static TourSurvey[] All =>
    [
        ExplorersPublishedSurvey,
        ExplorersClosedSurvey,
        ExplorersDeletedSurvey,
        SecondExplorersPublishedSurvey,
        SecondExplorersClosedSurvey,
        ExplorersAnsweredSurvey
    ];
}
