using FluentAssertions;
using Games.Domain.Quizzes;
using Games.Infrastructure.Persistence;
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
    public async Task A_quest_quiz_is_hidden_from_search_even_if_the_quiz_row_is_published()
    {
        var questQuiz = new Quiz("Fountain trail", "Find the fountain.", 0,
            [new QuizQuestion("Which stone?", [new("First", true), new("Second", false)])],
            45, 19, Guid.NewGuid());
        questQuiz.Publish();
        Factory.Reseed<GamesDbContext>([QuizSeed.PublishedFountainTrail, questQuiz]);

        var result = await SearchAsync("fountain trail");

        result.Hits.Should().Contain(hit => hit.Id == QuizSeed.PublishedFountainTrail.Id);
        result.Hits.Should().NotContain(hit => hit.Id == questQuiz.Id);
    }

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
    public async Task Published_social_challenge_is_not_found()
    {
        var result = await SearchAsync("joga na tvrdjavi");

        result.Hits.Should().NotContain(hit => hit.Id == SocialChallengeSeed.PublishedFortressYoga.Id);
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
