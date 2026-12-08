using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Search.Contracts;
using Xunit;

namespace Exploration.Tests.Integration.TourSearching;

// Exploration's search source is reached through the Search contract, the entry point the
// Search module calls, the same way Payment's tests reach IPaymentApi.
public class TourSearchQueryTests : BaseIntegrationTest
{
    public TourSearchQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData("kalemegdan")]
    [InlineData("KALEMEGDAN")]
    [InlineData("kalemgdan")]
    public async Task Tour_is_found_by_name_regardless_of_letter_case_and_typos(string text)
    {
        var result = await SearchAsync(text);

        result.Hits.Should().Contain(hit => hit.Id == TourSeed.PublishedBelgradeFortress.Id);
    }

    [Theory]
    [InlineData("djerdapska")]
    [InlineData("derdapska")]
    [InlineData("Đerdapska")]
    public async Task Tour_is_found_without_diacritics(string text)
    {
        var result = await SearchAsync(text);

        result.Hits.Should().Contain(hit => hit.Id == TourSeed.PublishedIronGate.Id);
    }

    [Fact]
    public async Task Match_in_the_name_ranks_above_match_in_the_description()
    {
        var result = await SearchAsync("kalemegdan");

        result.Hits.Select(hit => hit.Id).Should().ContainInOrder(TourSeed.PublishedBelgradeFortress.Id, TourSeed.PublishedIronGate.Id);
    }

    [Fact]
    public async Task Tour_is_found_by_the_name_of_a_public_keypoint()
    {
        var result = await SearchAsync("lepenski vir");

        result.Hits.Should().Contain(hit => hit.Id == TourSeed.PublishedIronGate.Id);
    }

    [Fact]
    public async Task Tour_is_not_found_by_the_name_of_a_hidden_keypoint()
    {
        var result = await SearchAsync("golubacki grad");

        result.Hits.Should().NotContain(hit => hit.Id == TourSeed.PublishedIronGate.Id);
    }

    [Theory]
    [InlineData("tvrdjavom")]
    [InlineData("vocnjaci")]
    public async Task Draft_and_archived_tours_are_not_found(string text)
    {
        var result = await SearchAsync(text);

        result.Hits.Should().NotContain(hit => hit.Id == TourSeed.FortressWalk.Id || hit.Id == TourSeed.ArchivedOrchards.Id);
    }

    [Fact]
    public async Task Typo_gets_the_closest_existing_word()
    {
        var result = await SearchAsync("kalemgdan");

        result.Suggestion!.Word.Should().Be("Kalemegdan");
        result.Suggestion.Similarity.Should().BeLessThan(1);
    }

    [Fact]
    public async Task Existing_word_is_its_own_suggestion()
    {
        var result = await SearchAsync("kalemegdan");

        result.Suggestion!.Similarity.Should().Be(1);
    }

    private async Task<SearchSourceResult> SearchAsync(string text)
    {
        using var scope = Factory.Services.CreateScope();
        var source = scope.ServiceProvider.GetServices<ISearchSource>().Single(source => source.Group == "tours");
        return await source.SearchAsync(text, 10);
    }
}
