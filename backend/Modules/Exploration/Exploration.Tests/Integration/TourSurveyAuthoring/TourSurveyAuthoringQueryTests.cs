using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourSurveyAuthoring;
using Exploration.Domain.TourSurveys;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSurveyAuthoring;

public class TourSurveyAuthoringQueryTests : BaseIntegrationTest
{
    public TourSurveyAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_lists_only_their_own_surveys()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var surveys = await client.GetFromJsonAsync<List<TourSurveyDto>>("/api/exploration/tour-surveys/mine", JsonOptions);

        surveys.Should().Contain(survey => survey.Id == TourSurveySeed.ExplorersPublishedSurvey.Id);
        surveys.Should().NotContain(survey => survey.Id == TourSurveySeed.SecondExplorersPublishedSurvey.Id);
        surveys.Should().NotContain(survey => survey.Id == TourSurveySeed.SecondExplorersClosedSurvey.Id);
    }

    [Fact]
    public async Task Author_does_not_list_deleted_surveys()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var surveys = await client.GetFromJsonAsync<List<TourSurveyDto>>("/api/exploration/tour-surveys/mine", JsonOptions);

        surveys.Should().NotContain(survey => survey.Id == TourSurveySeed.ExplorersDeletedSurvey.Id);
        surveys.Should().OnlyContain(survey => survey.Status != TourSurveyStatus.Deleted);
    }

    [Fact]
    public async Task Anonymous_user_cannot_list_surveys()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/exploration/tour-surveys/mine");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_list_surveys()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/exploration/tour-surveys/mine");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
