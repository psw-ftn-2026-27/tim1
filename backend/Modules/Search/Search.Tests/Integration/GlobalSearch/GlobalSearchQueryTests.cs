using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Games.Tests.Integration.Seeds;
using Search.Application.GlobalSearch;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Search.Tests.Integration.GlobalSearch;

public class GlobalSearchQueryTests : BaseIntegrationTest
{
    public GlobalSearchQueryTests(SearchApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Results_from_different_modules_are_grouped_by_kind_of_content()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=dunav", JsonOptions);

        result!.Groups.Single(group => group.Group == "tours").Hits
            .Should().Contain(hit => hit.Id == TourSeed.PublishedIronGate.Id);
        result.Groups.Single(group => group.Group == "clubs").Hits
            .Should().Contain(hit => hit.Id == ClubSeed.SecondExplorersCyclingClub.Id);
    }

    [Fact]
    public async Task Explorer_sees_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=joga", JsonOptions);

        result!.Groups.Single(group => group.Group == "challenges").Hits
            .Should().Contain(hit => hit.Id == SocialChallengeSeed.PublishedFortressYoga.Id);
    }

    [Fact]
    public async Task Administrator_does_not_see_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=joga", JsonOptions);

        result!.Groups.Should().NotContain(group => group.Group == "challenges");
    }

    [Fact]
    public async Task Group_shows_the_best_three_hits_and_counts_all_of_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=klub%20ljubitelja", JsonOptions);

        var clubs = result!.Groups.Single(group => group.Group == "clubs");
        clubs.Hits.Should().HaveCount(GlobalSearchQueries.HitsPerGroup);
        clubs.TotalCount.Should().BeGreaterThan(GlobalSearchQueries.HitsPerGroup);
    }

    [Fact]
    public async Task Typo_is_answered_with_results_and_the_closest_existing_word()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=kalemgdan", JsonOptions);

        result!.Suggestion.Should().Be("Kalemegdan");
        result.Groups.Single(group => group.Group == "tours").Hits
            .Should().Contain(hit => hit.Id == TourSeed.PublishedBelgradeFortress.Id);
    }

    [Fact]
    public async Task Existing_word_gets_no_suggestion()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=kalemegdan", JsonOptions);

        result!.Suggestion.Should().BeNull();
    }

    [Fact]
    public async Task Query_shorter_than_two_letters_finds_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<SearchResultDto>("/api/search?q=k", JsonOptions);

        result!.Groups.Should().BeEmpty();
        result.Suggestion.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_search()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/search?q=kalemegdan");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
