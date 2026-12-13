using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourSurveyResponding;
using Exploration.Domain.TourSurveys;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSurveyResponding;

public class TourSurveyRespondingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/exploration/tour-surveys";

    public TourSurveyRespondingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    private static int PublishedCount() => TourSurveySeed.All.Count(survey => survey.Status == TourSurveyStatus.Published);

    private static bool AnsweredBy(TourSurvey survey, Guid userId) => survey.Responses.Any(response => response.UserId == userId);

    [Fact]
    public async Task List_contains_only_published_surveys()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<PublishedTourSurveyDto>>($"{Url}/published?pageSize=50", JsonOptions);

        page!.Items.Should().Contain(survey => survey.Id == TourSurveySeed.ExplorersPublishedSurvey.Id);
        page.Items.Should().NotContain(survey => survey.Id == TourSurveySeed.ExplorersClosedSurvey.Id);
        page.Items.Should().NotContain(survey => survey.Id == TourSurveySeed.ExplorersDeletedSurvey.Id);
    }

    [Fact]
    public async Task List_marks_the_surveys_the_tourist_answered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<PublishedTourSurveyDto>>($"{Url}/published?pageSize=50", JsonOptions);

        page!.Items.Single(survey => survey.Id == TourSurveySeed.ExplorersAnsweredSurvey.Id).Answered.Should().BeTrue();
        page.Items.Single(survey => survey.Id == TourSurveySeed.ExplorersPublishedSurvey.Id).Answered.Should().BeFalse();
    }

    [Theory]
    [InlineData(TourSurveyAnswerFilter.Answered)]
    [InlineData(TourSurveyAnswerFilter.Unanswered)]
    public async Task Filter_returns_only_answered_or_only_unanswered_surveys(TourSurveyAnswerFilter filter)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var wantAnswered = filter == TourSurveyAnswerFilter.Answered;
        var expectedIds = TourSurveySeed.All
            .Where(survey => survey.Status == TourSurveyStatus.Published)
            .Where(survey => AnsweredBy(survey, WellKnownUsers.SecondExplorer) == wantAnswered)
            .Select(survey => survey.Id);

        var page = await client.GetFromJsonAsync<PageResult<PublishedTourSurveyDto>>($"{Url}/published?filter={filter}&pageSize=50", JsonOptions);

        page!.Items.Select(survey => survey.Id).Should().BeEquivalentTo(expectedIds);
        page.TotalCount.Should().Be(expectedIds.Count());
    }

    [Fact]
    public async Task Pages_split_the_surveys_by_page_size()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var first = await client.GetFromJsonAsync<PageResult<PublishedTourSurveyDto>>($"{Url}/published?page=1&pageSize=2", JsonOptions);
        var second = await client.GetFromJsonAsync<PageResult<PublishedTourSurveyDto>>($"{Url}/published?page=2&pageSize=2", JsonOptions);

        first!.Items.Should().HaveCount(2);
        first.TotalCount.Should().Be(PublishedCount());
        second!.Items.Should().HaveCount(Math.Min(2, PublishedCount() - 2));
        second.Items.Select(survey => survey.Id).Should().NotIntersectWith(first.Items.Select(survey => survey.Id));
    }

    [Fact]
    public async Task Survey_shows_only_the_response_of_the_caller()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var survey = await client.GetFromJsonAsync<RespondableTourSurveyDto>($"{Url}/{TourSurveySeed.ExplorersAnsweredSurvey.Id}/respondable", JsonOptions);

        survey!.Name.Should().Be(TourSurveySeed.ExplorersAnsweredSurvey.Name);
        var expected = TourSurveySeed.ExplorersAnsweredSurvey.Responses.Single(response => response.UserId == WellKnownUsers.SecondExplorer);
        survey.Response!.Tags.Should().Equal(expected.Tags);
        survey.Response.Difficulties.Should().Equal(expected.Difficulties);
    }

    [Fact]
    public async Task Survey_that_is_not_published_is_not_returned()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"{Url}/{TourSurveySeed.ExplorersClosedSurvey.Id}/respondable");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_list_published_surveys()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"{Url}/published");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_list_published_surveys()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{Url}/published");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_open_a_survey_to_answer()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"{Url}/{TourSurveySeed.ExplorersPublishedSurvey.Id}/respondable");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_open_a_survey_to_answer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{Url}/{TourSurveySeed.ExplorersPublishedSurvey.Id}/respondable");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
