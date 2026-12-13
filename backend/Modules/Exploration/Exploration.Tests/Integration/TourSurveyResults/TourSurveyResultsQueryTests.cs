using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourSurveyResults;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSurveyResults;

public class TourSurveyResultsQueryTests : BaseIntegrationTest
{
    private static readonly string ResultsUrl = $"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersAnsweredSurvey.Id}/results";
    private static readonly string ResponsesUrl = $"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersAnsweredSurvey.Id}/responses";

    public TourSurveyResultsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_gets_the_combined_results_of_their_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var survey = TourSurveySeed.ExplorersAnsweredSurvey;

        var results = await client.GetFromJsonAsync<TourSurveyResultsDto>(ResultsUrl, JsonOptions);

        results!.Name.Should().Be(survey.Name);
        results.DifficultyVotes.Should().HaveCount(survey.GetDifficultyVotes().Count);
        results.TagVotes.Select(vote => vote.Tag).Should().BeEquivalentTo(survey.GetTagVotes().Keys);
        results.TransportDistribution.Should().HaveCount(survey.GetTransportDistribution().Count);
        results.Locations.Should().HaveCount(survey.Responses.Count);
        results.MostDemandedArea!.ResponseCount.Should().Be(survey.GetMostDemandedArea()!.ResponseCount);
    }

    [Fact]
    public async Task Author_gets_a_page_of_the_answers_to_their_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var survey = TourSurveySeed.ExplorersAnsweredSurvey;

        var page = await client.GetFromJsonAsync<PageResult<TourSurveyAnswerDto>>($"{ResponsesUrl}?page=1&pageSize=1", JsonOptions);

        page!.Items.Should().HaveCount(1);
        page.TotalCount.Should().Be(survey.Responses.Count);
    }

    [Fact]
    public async Task User_does_not_see_the_results_of_another_authors_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(ResultsUrl);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task User_does_not_see_the_answers_to_another_authors_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(ResponsesUrl);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("results")]
    [InlineData("responses")]
    public async Task Anonymous_user_cannot_see_survey_results(string path)
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersAnsweredSurvey.Id}/{path}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("results")]
    [InlineData("responses")]
    public async Task Administrator_cannot_see_survey_results(string path)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersAnsweredSurvey.Id}/{path}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
