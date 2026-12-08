using FluentAssertions;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Search.Contracts;
using Xunit;

namespace Games.Tests.Integration.ChallengeSearching;

// Games' search source is reached through the Search contract, the entry point the Search module calls.
public class ChallengeSearchQueryTests : BaseIntegrationTest
{
    public ChallengeSearchQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Quiz_is_found_by_name_with_a_typo()
    {
        var result = await SearchAsync("fountian");

        result.Hits.Should().Contain(hit => hit.Id == QuizSeed.PublishedFountainTrail.Id && hit.Type == "Quiz");
    }

    [Fact]
    public async Task Location_challenge_is_found_without_diacritics()
    {
        var result = await SearchAsync("trga slobode");

        result.Hits.Should().Contain(hit => hit.Id == LocationChallengeSeed.PublishedSquareHunt.Id && hit.Type == "LocationChallenge");
    }

    [Fact]
    public async Task Social_challenge_is_found_with_dj_written_for_dj_letter()
    {
        var result = await SearchAsync("joga na tvrdjavi");

        result.Hits.Should().Contain(hit => hit.Id == SocialChallengeSeed.PublishedFortressYoga.Id && hit.Type == "SocialChallenge");
    }

    [Theory]
    [InlineData("vecernja setnja kejom")]
    [InlineData("dunavski park")]
    [InlineData("piknik na strandu")]
    [InlineData("the park")]
    public async Task Draft_retired_and_archived_challenges_are_not_found(string text)
    {
        var result = await SearchAsync(text);

        var hidden = new[]
        {
            SocialChallengeSeed.DraftQuayWalk.Id, SocialChallengeSeed.RetiredParkRun.Id, SocialChallengeSeed.ArchivedBeachPicnic.Id,
            LocationChallengeSeed.RetiredParkHunt.Id, QuizSeed.RetiredPark.Id
        };
        result.Hits.Should().NotContain(hit => hidden.Contains(hit.Id));
    }

    private async Task<SearchSourceResult> SearchAsync(string text)
    {
        using var scope = Factory.Services.CreateScope();
        var source = scope.ServiceProvider.GetServices<ISearchSource>().Single(source => source.Group == "challenges");
        return await source.SearchAsync(text, 10);
    }
}
