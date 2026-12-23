using Exploration.Domain.Tours;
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

    private static readonly Guid Tourist = WellKnownUsers.SecondExplorer;

    private static readonly Coordinate Belgrade = new(44.8, 20.4);

    private static TourSurvey CreateAnsweredSurvey()
    {
        var survey = CreatePublishedSurvey();
        survey.AddResponse(Tourist, [TourDifficulty.Easy], ["jezero"], Belgrade, null);
        return survey;
    }

    private static TourSurvey CreateSurveyAnsweredThenIn(TourSurveyStatus status)
    {
        var survey = CreateAnsweredSurvey();
        if (status != TourSurveyStatus.Published)
        {
            survey.Close();
        }
        if (status == TourSurveyStatus.Deleted)
        {
            survey.Delete();
        }
        return survey;
    }

    [Fact]
    public void Response_requires_at_least_one_difficulty()
    {
        var survey = CreatePublishedSurvey();

        var answering = () => survey.AddResponse(Tourist, [], ["jezero"], Belgrade, null);

        answering.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Response_requires_at_least_one_tag(string tag)
    {
        var survey = CreatePublishedSurvey();

        var answering = () => survey.AddResponse(Tourist, [TourDifficulty.Easy], [tag], Belgrade, null);

        answering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Repeated_difficulties_and_tags_count_once()
    {
        var survey = CreatePublishedSurvey();

        survey.AddResponse(Tourist, [TourDifficulty.Easy, TourDifficulty.Easy], ["jezero", "jezero"], Belgrade, null);

        var response = survey.Responses.Single();
        response.Difficulties.Should().Equal(TourDifficulty.Easy);
        response.Tags.Should().Equal("jezero");
    }

    [Fact]
    public void Tags_are_trimmed_and_lowercased_so_tags_that_differ_only_in_that_count_once()
    {
        var survey = CreatePublishedSurvey();

        survey.AddResponse(Tourist, [TourDifficulty.Easy], ["  Jezero ", "jezero", "PLANINA"], Belgrade, null);

        survey.Responses.Single().Tags.Should().Equal("jezero", "planina");
    }

    [Fact]
    public void Tourist_who_has_not_answered_answers_a_published_survey()
    {
        var survey = CreatePublishedSurvey();

        survey.AddResponse(Tourist, [TourDifficulty.Moderate], ["jezero"], Belgrade, TransportMode.Walking);

        var response = survey.Responses.Single();
        response.UserId.Should().Be(Tourist);
        response.Difficulties.Should().Equal(TourDifficulty.Moderate);
        response.Tags.Should().Equal("jezero");
        response.Location.Should().Be(Belgrade);
        response.Transport.Should().Be(TransportMode.Walking);
    }

    [Fact]
    public void Tourist_cannot_answer_a_survey_twice()
    {
        var survey = CreateAnsweredSurvey();

        var answering = () => survey.AddResponse(Tourist, [TourDifficulty.Hard], ["planina"], Belgrade, null);

        answering.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TourSurveyStatus.Closed)]
    [InlineData(TourSurveyStatus.Deleted)]
    public void Survey_that_is_not_published_cannot_be_answered(TourSurveyStatus status)
    {
        var survey = CreateSurveyIn(status);

        var answering = () => survey.AddResponse(Tourist, [TourDifficulty.Easy], ["jezero"], Belgrade, null);

        answering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Change_replaces_the_values_of_the_tourists_response()
    {
        var survey = CreateAnsweredSurvey();
        var newLocation = new Coordinate(43.3, 21.9);

        survey.ChangeResponse(Tourist, [TourDifficulty.Hard], ["planina"], newLocation, TransportMode.Car);

        var response = survey.Responses.Single();
        response.Difficulties.Should().Equal(TourDifficulty.Hard);
        response.Tags.Should().Equal("planina");
        response.Location.Should().Be(newLocation);
        response.Transport.Should().Be(TransportMode.Car);
    }

    [Fact]
    public void Tourist_without_a_response_cannot_change_it()
    {
        var survey = CreatePublishedSurvey();

        var change = () => survey.ChangeResponse(Tourist, [TourDifficulty.Hard], ["planina"], Belgrade, null);

        change.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TourSurveyStatus.Closed)]
    [InlineData(TourSurveyStatus.Deleted)]
    public void Response_to_a_survey_that_is_not_published_cannot_be_changed(TourSurveyStatus status)
    {
        var survey = CreateSurveyAnsweredThenIn(status);

        var change = () => survey.ChangeResponse(Tourist, [TourDifficulty.Hard], ["planina"], Belgrade, null);

        change.Should().Throw<DomainException>();
    }

    [Fact]
    public void Delete_removes_the_tourists_response()
    {
        var survey = CreateAnsweredSurvey();

        survey.DeleteResponse(Tourist);

        survey.Responses.Should().BeEmpty();
    }

    [Fact]
    public void Tourist_without_a_response_cannot_delete_it()
    {
        var survey = CreatePublishedSurvey();

        var deletion = () => survey.DeleteResponse(Tourist);

        deletion.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TourSurveyStatus.Closed)]
    [InlineData(TourSurveyStatus.Deleted)]
    public void Response_to_a_survey_that_is_not_published_cannot_be_deleted(TourSurveyStatus status)
    {
        var survey = CreateSurveyAnsweredThenIn(status);

        var deletion = () => survey.DeleteResponse(Tourist);

        deletion.Should().Throw<DomainException>();
    }

    private static TourSurvey CreateSurveyIn(TourSurveyStatus status) => status switch
    {
        TourSurveyStatus.Published => CreatePublishedSurvey(),
        TourSurveyStatus.Closed => CreateClosedSurvey(),
        _ => CreateDeletedSurvey()
    };
}
