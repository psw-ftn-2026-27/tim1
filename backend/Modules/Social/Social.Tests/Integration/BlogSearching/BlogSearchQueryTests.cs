using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Search.Contracts;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.BlogSearching;

// Social's search sources are reached through the Search contract, the entry point the Search module calls.
public class BlogSearchQueryTests : BaseIntegrationTest
{
    public BlogSearchQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Blog_is_found_by_description_without_diacritics()
    {
        var result = await SearchAsync("palickog jezera");

        result.Hits.Should().Contain(hit => hit.Id == BlogSeed.VotedLakeShore.Id && hit.Type == "Blog");
    }

    [Fact]
    public async Task Blog_is_found_by_title_with_a_typo()
    {
        var result = await SearchAsync("muzej poseta");

        result.Hits.Should().Contain(hit => hit.Id == BlogSeed.CommentedMuseumVisit.Id);
    }

    [Theory]
    [InlineData("festival na tvrdjavi")]
    [InlineData("utisci sa tvrdjave")]
    public async Task Archived_and_draft_blogs_are_not_found(string text)
    {
        var result = await SearchAsync(text);

        result.Hits.Should().NotContain(hit => hit.Id == BlogSeed.CommentedArchivedFestival.Id || hit.Id == BlogSeed.FortressImpressions.Id);
    }

    private async Task<SearchSourceResult> SearchAsync(string text)
    {
        using var scope = Factory.Services.CreateScope();
        var source = scope.ServiceProvider.GetServices<ISearchSource>().Single(source => source.Group == "blogs");
        return await source.SearchAsync(text, 10);
    }
}
