using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourSurveyAuthoring;
using Exploration.Domain.TourSurveys;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSurveyAuthoring;

public class TourSurveyAuthoringCommandTests : BaseIntegrationTest
{
    public TourSurveyAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_creates_a_published_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourSurveyDto("Nova anketa", "Opis nove ankete.");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var surveyCountBefore = arrangeContext.TourSurveys.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Count().Should().Be(surveyCountBefore + 1);
        var stored = assertContext.TourSurveys.Single(survey => survey.Name == request.Name);
        stored.AuthorId.Should().Be(WellKnownUsers.Explorer);
        stored.Description.Should().Be(request.Description);
        stored.Status.Should().Be(TourSurveyStatus.Published);
    }

    [Fact]
    public async Task Author_cannot_create_a_survey_without_a_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourSurveyDto("   ", "Opis nove ankete.");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var surveyCountBefore = arrangeContext.TourSurveys.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/tour-surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Count().Should().Be(surveyCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_survey()
    {
        var client = Factory.CreateClient();
        var request = new CreateTourSurveyDto("Nova anketa", "Opis nove ankete.");

        var response = await client.PostAsJsonAsync("/api/exploration/tour-surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_create_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateTourSurveyDto("Nova anketa", "Opis nove ankete.");

        var response = await client.PostAsJsonAsync("/api/exploration/tour-surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_closes_their_published_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersPublishedSurvey.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(survey => survey.Id == TourSurveySeed.ExplorersPublishedSurvey.Id)
            .Status.Should().Be(TourSurveyStatus.Closed);
    }

    [Fact]
    public async Task Author_cannot_close_a_survey_of_another_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.SecondExplorersPublishedSurvey.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(survey => survey.Id == TourSurveySeed.SecondExplorersPublishedSurvey.Id)
            .Status.Should().Be(TourSurveyStatus.Published);
    }

    [Fact]
    public async Task Anonymous_user_cannot_close_a_survey()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersPublishedSurvey.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_close_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersPublishedSurvey.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_publishes_their_closed_survey_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersClosedSurvey.Id}/reopen", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(survey => survey.Id == TourSurveySeed.ExplorersClosedSurvey.Id)
            .Status.Should().Be(TourSurveyStatus.Published);
    }

    [Fact]
    public async Task Author_cannot_publish_again_a_survey_of_another_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.SecondExplorersClosedSurvey.Id}/reopen", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(survey => survey.Id == TourSurveySeed.SecondExplorersClosedSurvey.Id)
            .Status.Should().Be(TourSurveyStatus.Closed);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_a_survey_again()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersClosedSurvey.Id}/reopen", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_publish_a_survey_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersClosedSurvey.Id}/reopen", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_deletes_their_closed_survey_and_the_row_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersClosedSurvey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(survey => survey.Id == TourSurveySeed.ExplorersClosedSurvey.Id)
            .Status.Should().Be(TourSurveyStatus.Deleted);
    }

    [Fact]
    public async Task Author_cannot_delete_a_survey_of_another_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/exploration/tour-surveys/{TourSurveySeed.SecondExplorersClosedSurvey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(survey => survey.Id == TourSurveySeed.SecondExplorersClosedSurvey.Id)
            .Status.Should().Be(TourSurveyStatus.Closed);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_survey()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersClosedSurvey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/exploration/tour-surveys/{TourSurveySeed.ExplorersClosedSurvey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
