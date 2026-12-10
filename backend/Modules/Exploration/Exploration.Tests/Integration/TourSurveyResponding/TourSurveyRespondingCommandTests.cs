using System.Net;
using System.Net.Http.Json;
using Exploration.Application.Tours;
using Exploration.Application.TourSurveyResponding;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSurveyResponding;

public class TourSurveyRespondingCommandTests : BaseIntegrationTest
{
    public TourSurveyRespondingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    private static string ResponseUrl(Guid surveyId) => $"/api/exploration/tour-surveys/{surveyId}/response";

    private static TourSurveyResponseDto ValidResponse() =>
        new([TourDifficulty.Easy, TourDifficulty.Moderate], ["Jezero"], new CoordinateDto(44.8, 20.4), TransportMode.Bicycle);

    [Fact]
    public async Task Tourist_answers_a_published_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var survey = TourSurveySeed.ExplorersPublishedSurvey;

        var response = await client.PostAsJsonAsync(ResponseUrl(survey.Id), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourSurveys.Single(s => s.Id == survey.Id).Responses.Single();
        stored.UserId.Should().Be(WellKnownUsers.SecondExplorer);
        stored.Difficulties.Should().Equal(TourDifficulty.Easy, TourDifficulty.Moderate);
        stored.Tags.Should().Equal("jezero");
        stored.Location.Latitude.Should().Be(44.8);
        stored.Transport.Should().Be(TransportMode.Bicycle);
    }

    [Fact]
    public async Task Response_without_difficulties_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var survey = TourSurveySeed.ExplorersPublishedSurvey;
        var request = ValidResponse() with { Difficulties = [] };

        var response = await client.PostAsJsonAsync(ResponseUrl(survey.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(s => s.Id == survey.Id).Responses.Should().BeEmpty();
    }

    [Fact]
    public async Task Tourist_cannot_answer_a_survey_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsJsonAsync(ResponseUrl(Guid.NewGuid()), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer_a_survey()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(ResponseUrl(TourSurveySeed.ExplorersPublishedSurvey.Id), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(ResponseUrl(TourSurveySeed.ExplorersPublishedSurvey.Id), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_changes_their_response()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var survey = TourSurveySeed.ExplorersAnsweredSurvey;
        var request = new TourSurveyResponseDto([TourDifficulty.Hard], ["Planina"], new CoordinateDto(43.3, 21.9), null);

        var response = await client.PutAsJsonAsync(ResponseUrl(survey.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourSurveys.Single(s => s.Id == survey.Id).Responses
            .Single(r => r.UserId == WellKnownUsers.SecondExplorer);
        stored.Difficulties.Should().Equal(TourDifficulty.Hard);
        stored.Tags.Should().Equal("planina");
        stored.Location.Latitude.Should().Be(43.3);
        stored.Transport.Should().BeNull();
    }

    [Fact]
    public async Task Tourist_cannot_change_a_response_they_have_not_given()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var survey = TourSurveySeed.ExplorersPublishedSurvey;

        var response = await client.PutAsJsonAsync(ResponseUrl(survey.Id), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(s => s.Id == survey.Id).Responses.Should().BeEmpty();
    }

    [Fact]
    public async Task Tourist_cannot_change_a_response_to_a_survey_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(ResponseUrl(Guid.NewGuid()), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_response()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(ResponseUrl(TourSurveySeed.ExplorersAnsweredSurvey.Id), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_response()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(ResponseUrl(TourSurveySeed.ExplorersAnsweredSurvey.Id), ValidResponse());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_deletes_their_response()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var survey = TourSurveySeed.ExplorersAnsweredSurvey;

        var response = await client.DeleteAsync(ResponseUrl(survey.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourSurveys.Single(s => s.Id == survey.Id).Responses
            .Should().NotContain(r => r.UserId == WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Tourist_cannot_delete_a_response_they_have_not_given()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var survey = TourSurveySeed.ExplorersPublishedSurvey;

        var response = await client.DeleteAsync(ResponseUrl(survey.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Tourist_cannot_delete_a_response_to_a_survey_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.DeleteAsync(ResponseUrl(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_response()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(ResponseUrl(TourSurveySeed.ExplorersAnsweredSurvey.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_response()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(ResponseUrl(TourSurveySeed.ExplorersAnsweredSurvey.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
