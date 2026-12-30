using Exploration.Domain.Tours;
using Exploration.Domain.TourSurveys;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourSurveys;

public class TourSurveySuggestionTests
{
    private static TourSurvey CreateSurvey() =>
        new(WellKnownUsers.Explorer, "Planinske ture", "Da li biste išli na ture u planini?");

    private static void Answer(TourSurvey survey, TourDifficulty difficulty, params string[] tags) =>
        survey.AddResponse(Guid.NewGuid(), [difficulty], [.. tags], new Coordinate(44.0, 20.0), null);

    private static TourSurvey SurveyWithAnswers(int count)
    {
        var survey = CreateSurvey();
        for (var i = 0; i < count; i++)
        {
            Answer(survey, TourDifficulty.Easy, "planina");
        }
        return survey;
    }

    [Fact]
    public void Survey_with_five_responses_gives_a_suggestion()
    {
        var survey = SurveyWithAnswers(5);

        var suggestion = survey.GetTourSuggestion();

        suggestion.Should().NotBeNull();
        suggestion!.Location.Should().Be(new Coordinate(44.0, 20.0));
    }

    [Fact]
    public void Survey_with_four_responses_gives_no_suggestion()
    {
        var survey = SurveyWithAnswers(4);

        var suggestion = survey.GetTourSuggestion();

        suggestion.Should().BeNull();
    }

    [Fact]
    public void Suggested_difficulty_is_the_one_with_the_most_votes()
    {
        var survey = CreateSurvey();
        Answer(survey, TourDifficulty.Hard, "planina");
        Answer(survey, TourDifficulty.Hard, "planina");
        Answer(survey, TourDifficulty.Hard, "planina");
        Answer(survey, TourDifficulty.Easy, "planina");
        Answer(survey, TourDifficulty.Moderate, "planina");

        var suggestion = survey.GetTourSuggestion();

        suggestion!.Difficulty.Should().Be(TourDifficulty.Hard);
    }

    [Fact]
    public void Suggested_difficulty_is_the_easier_one_on_a_tie()
    {
        var survey = CreateSurvey();
        for (var i = 0; i < 5; i++)
        {
            survey.AddResponse(Guid.NewGuid(), [TourDifficulty.Hard, TourDifficulty.Moderate], ["planina"], new Coordinate(44.0, 20.0), null);
        }

        var suggestion = survey.GetTourSuggestion();

        suggestion!.Difficulty.Should().Be(TourDifficulty.Moderate);
    }

    [Fact]
    public void Suggested_tags_are_at_most_three_with_the_most_votes()
    {
        var survey = CreateSurvey();
        Answer(survey, TourDifficulty.Easy, "jezero", "planina", "vino", "reka");
        Answer(survey, TourDifficulty.Easy, "jezero", "planina", "vino");
        Answer(survey, TourDifficulty.Easy, "jezero", "planina", "vino");
        Answer(survey, TourDifficulty.Easy, "jezero");
        Answer(survey, TourDifficulty.Easy, "reka");

        var suggestion = survey.GetTourSuggestion();

        suggestion!.Tags.Should().Equal("jezero", "planina", "vino");
    }

    [Fact]
    public void Suggested_tags_are_alphabetical_on_a_tie()
    {
        var survey = CreateSurvey();
        Answer(survey, TourDifficulty.Easy, "vino");
        Answer(survey, TourDifficulty.Easy, "planina");
        Answer(survey, TourDifficulty.Easy, "reka");
        Answer(survey, TourDifficulty.Easy, "jezero");
        Answer(survey, TourDifficulty.Easy, "dolina");

        var suggestion = survey.GetTourSuggestion();

        suggestion!.Tags.Should().Equal("dolina", "jezero", "planina");
    }
}
