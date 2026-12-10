using Exploration.Domain.TourSurveys;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourSurveys;

public class TourSurveyTests
{
    private static TourSurvey CreatePublishedSurvey() =>
        new(WellKnownUsers.Explorer, "Planinske ture", "Da li biste išli na ture u planini?");

    private static TourSurvey CreateClosedSurvey()
    {
        var survey = CreatePublishedSurvey();
        survey.Close();
        return survey;
    }

    private static TourSurvey CreateDeletedSurvey()
    {
        var survey = CreateClosedSurvey();
        survey.Delete();
        return survey;
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void New_survey_requires_a_name(string name)
    {
        var creation = () => new TourSurvey(WellKnownUsers.Explorer, name, "Opis upitnika.");

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void New_survey_requires_a_description(string description)
    {
        var creation = () => new TourSurvey(WellKnownUsers.Explorer, "Naziv upitnika", description);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_survey_is_closed()
    {
        var survey = CreatePublishedSurvey();

        survey.Close();

        survey.Status.Should().Be(TourSurveyStatus.Closed);
    }

    [Fact]
    public void Closed_survey_is_published_again()
    {
        var survey = CreateClosedSurvey();

        survey.Reopen();

        survey.Status.Should().Be(TourSurveyStatus.Published);
    }

    [Fact]
    public void Closed_survey_is_deleted()
    {
        var survey = CreateClosedSurvey();

        survey.Delete();

        survey.Status.Should().Be(TourSurveyStatus.Deleted);
    }

    [Theory]
    [InlineData(TourSurveyStatus.Closed)]
    [InlineData(TourSurveyStatus.Deleted)]
    public void Survey_that_is_not_published_cannot_be_closed(TourSurveyStatus status)
    {
        var survey = CreateSurveyIn(status);

        var closing = () => survey.Close();

        closing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TourSurveyStatus.Published)]
    [InlineData(TourSurveyStatus.Deleted)]
    public void Survey_that_is_not_closed_cannot_be_published_again(TourSurveyStatus status)
    {
        var survey = CreateSurveyIn(status);

        var reopening = () => survey.Reopen();

        reopening.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TourSurveyStatus.Published)]
    [InlineData(TourSurveyStatus.Deleted)]
    public void Survey_that_is_not_closed_cannot_be_deleted(TourSurveyStatus status)
    {
        var survey = CreateSurveyIn(status);

        var deletion = () => survey.Delete();

        deletion.Should().Throw<DomainException>();
    }

    private static TourSurvey CreateSurveyIn(TourSurveyStatus status) => status switch
    {
        TourSurveyStatus.Published => CreatePublishedSurvey(),
        TourSurveyStatus.Closed => CreateClosedSurvey(),
        _ => CreateDeletedSurvey()
    };
}
