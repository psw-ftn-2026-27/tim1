using Exploration.Domain.Tours;
using Exploration.Domain.TourSurveys;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourSurveys;

public class TourSurveyResultsTests
{
    private static TourSurvey CreateSurvey() =>
        new(WellKnownUsers.Explorer, "Planinske ture", "Da li biste išli na ture u planini?");

    private static void Answer(TourSurvey survey, double latitude, double longitude, TransportMode? transport = null) =>
        survey.AddResponse(Guid.NewGuid(), [TourDifficulty.Easy], ["planina"], new Coordinate(latitude, longitude), transport);

    [Fact]
    public void Most_demanded_area_holds_the_most_responses_within_two_kilometers()
    {
        var survey = CreateSurvey();
        Answer(survey, 44.00, 20.0);
        Answer(survey, 44.01, 20.0);
        Answer(survey, 44.02, 20.0);
        Answer(survey, 45.00, 21.0);

        var area = survey.GetMostDemandedArea();

        area!.Center.Should().Be(new Coordinate(44.01, 20.0));
        area.ResponseCount.Should().Be(3);
    }

    [Fact]
    public void Most_demanded_area_prefers_the_northern_one_on_a_tie()
    {
        var survey = CreateSurvey();
        Answer(survey, 44.00, 20.0);
        Answer(survey, 44.01, 20.0);

        var area = survey.GetMostDemandedArea();

        area!.Center.Should().Be(new Coordinate(44.01, 20.0));
    }

    [Fact]
    public void Most_demanded_area_prefers_the_western_one_on_a_tie_in_the_north()
    {
        var survey = CreateSurvey();
        Answer(survey, 44.0, 20.01);
        Answer(survey, 44.0, 20.00);

        var area = survey.GetMostDemandedArea();

        area!.Center.Should().Be(new Coordinate(44.0, 20.0));
    }

    [Fact]
    public void Response_without_transport_is_not_counted_in_the_transport_distribution()
    {
        var survey = CreateSurvey();
        Answer(survey, 44.0, 20.0, TransportMode.Bicycle);
        Answer(survey, 44.1, 20.1, null);

        var distribution = survey.GetTransportDistribution();

        distribution.Should().Equal(new Dictionary<TransportMode, int> { [TransportMode.Bicycle] = 1 });
    }
}
