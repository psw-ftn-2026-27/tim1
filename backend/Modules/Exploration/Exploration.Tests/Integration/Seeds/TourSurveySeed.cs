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
    public static readonly TourSurvey ExplorersSurveyWithFiveAnswers;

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

        ExplorersSurveyWithFiveAnswers = new TourSurvey(WellKnownUsers.Explorer, "Ture po Fruškoj gori", "Koje ture po Fruškoj gori vas zanimaju?");
        ExplorersSurveyWithFiveAnswers.AddResponse(Guid.NewGuid(), [TourDifficulty.Easy], ["priroda", "manastiri"], new Coordinate(45.15, 19.80), TransportMode.Walking);
        ExplorersSurveyWithFiveAnswers.AddResponse(Guid.NewGuid(), [TourDifficulty.Easy], ["priroda"], new Coordinate(45.16, 19.81), TransportMode.Bicycle);
        ExplorersSurveyWithFiveAnswers.AddResponse(Guid.NewGuid(), [TourDifficulty.Moderate], ["priroda", "vino"], new Coordinate(45.15, 19.82), null);
        ExplorersSurveyWithFiveAnswers.AddResponse(Guid.NewGuid(), [TourDifficulty.Hard], ["manastiri"], new Coordinate(45.14, 19.80), TransportMode.Walking);
        ExplorersSurveyWithFiveAnswers.AddResponse(Guid.NewGuid(), [TourDifficulty.Easy], ["vino"], new Coordinate(45.15, 19.79), null);
    }

    public static TourSurvey[] All =>
    [
        ExplorersPublishedSurvey,
        ExplorersClosedSurvey,
        ExplorersDeletedSurvey,
        SecondExplorersPublishedSurvey,
        SecondExplorersClosedSurvey,
        ExplorersAnsweredSurvey,
        ExplorersSurveyWithFiveAnswers
    ];
}
