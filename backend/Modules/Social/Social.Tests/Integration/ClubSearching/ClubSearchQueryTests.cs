using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Search.Contracts;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubSearching;

// Social's search sources are reached through the Search contract, the entry point the Search module calls.
public class ClubSearchQueryTests : BaseIntegrationTest
{
    public ClubSearchQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Club_is_found_by_name_without_diacritics()
    {
        var result = await SearchAsync("citaoci");

        result.Hits.Should().Contain(hit => hit.Id == ClubSeed.ReadersClubWithSecondExplorerAsModeratorAndThirdExplorersPendingRequest.Id && hit.Type == "Club");
    }

    [Fact]
    public async Task Club_is_found_by_name_with_a_typo()
    {
        var result = await SearchAsync("fotgrafi");

        result.Hits.Should().Contain(hit => hit.Id == ClubSeed.PhotographersClub.Id);
    }

    [Fact]
    public async Task Closed_club_is_not_found()
    {
        var result = await SearchAsync("jedrilicari");

        result.Hits.Should().NotContain(hit => hit.Id == ClubSeed.ClosedSailorsClub.Id);
    }

    private async Task<SearchSourceResult> SearchAsync(string text)
    {
        using var scope = Factory.Services.CreateScope();
        var source = scope.ServiceProvider.GetServices<ISearchSource>().Single(source => source.Group == "clubs");
        return await source.SearchAsync(text, 10);
    }
}
