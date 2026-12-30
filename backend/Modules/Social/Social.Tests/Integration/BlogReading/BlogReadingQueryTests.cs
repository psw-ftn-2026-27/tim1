using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.BlogReading;
using Social.Application.Blogs;
using Social.Domain.Blogs;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.BlogReading;

public class BlogReadingQueryTests : BaseIntegrationTest
{
    public BlogReadingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Only_published_and_archived_blogs_are_listed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published", JsonOptions);

        blogs!.Items.Should().OnlyContain(blog => blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Archived);
        blogs.Items.Should().Contain(blog => blog.Id == BlogSeed.PublishedRiverbank.Id);
        blogs.Items.Should().NotContain(blog => blog.Id == BlogSeed.FortressImpressions.Id);
        blogs.TotalCount.Should().Be(BlogSeed.All.Count(blog =>
            blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Archived));
    }

    [Theory]
    [InlineData("zalasci na keju")]
    [InlineData("zalasc na keju")]
    [InlineData("vecernje setnje")]
    public async Task Blogs_are_found_by_title_or_description_without_diacritics_or_with_a_typo(string q)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>($"/api/social/blogs/published?q={q}", JsonOptions);

        blogs!.Items.Should().Contain(blog => blog.Id == BlogSeed.PublishedRiverbank.Id);
        blogs.Items.Should().OnlyContain(blog => blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Archived);
    }

    [Fact]
    public async Task Archived_blog_is_found_by_the_search_text_unlike_in_the_global_search()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published?q=festival na tvrdjavi", JsonOptions);

        blogs!.Items.Should().Contain(blog => blog.Id == BlogSeed.CommentedArchivedFestival.Id);
    }

    [Fact]
    public async Task Search_text_of_only_spaces_lists_every_blog()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published?q=%20%20%20", JsonOptions);

        blogs!.TotalCount.Should().Be(BlogSeed.All.Count(blog =>
            blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Archived));
    }

    [Fact]
    public async Task Total_count_follows_the_search_text_when_the_list_is_paged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published?q=zalasci na keju&page=1&pageSize=1", JsonOptions);

        blogs!.Items.Should().ContainSingle();
        blogs.TotalCount.Should().BeLessThan(BlogSeed.All.Count(blog =>
            blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Archived));
    }

    [Fact]
    public async Task Archived_blog_is_listed_for_readers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published", JsonOptions);

        blogs!.Items.Should().ContainSingle(blog => blog.Id == BlogSeed.CommentedArchivedFestival.Id)
            .Which.Status.Should().Be(BlogStatus.Archived);
    }

    [Fact]
    public async Task Listed_blogs_show_the_username_of_their_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published", JsonOptions);

        blogs!.Items.Should().ContainSingle(blog => blog.Id == BlogSeed.PublishedDemoExplorersMarket.Id)
            .Which.AuthorName.Should().Be("explorer1");
    }

    [Fact]
    public async Task Blog_page_shows_the_username_of_the_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blog = await client.GetFromJsonAsync<BlogDetailDto>(
            $"/api/social/blogs/{BlogSeed.PublishedDemoExplorersMarket.Id}", JsonOptions);

        blog!.AuthorName.Should().Be("explorer1");
    }

    [Fact]
    public async Task Published_blog_is_shown_with_its_comments()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blog = await client.GetFromJsonAsync<BlogDetailDto>(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}", JsonOptions);

        blog!.Id.Should().Be(BlogSeed.CommentedMuseumVisit.Id);
        blog.Title.Should().Be(BlogSeed.CommentedMuseumVisit.Title);
        blog.Status.Should().Be(BlogStatus.Published);
        blog.Comments.Should().ContainSingle(comment => comment.UserId == WellKnownUsers.Administrator);
    }

    [Fact]
    public async Task Blog_comments_show_their_author_names_and_only_the_users_fresh_comment_can_be_changed()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var blog = await client.GetFromJsonAsync<BlogDetailDto>(
            $"/api/social/blogs/{BlogSeed.CommentedByDemoUsersBridge.Id}", JsonOptions);

        blog!.Comments.Should().OnlyContain(comment => !string.IsNullOrEmpty(comment.AuthorName));
        blog.Comments.Single(comment => comment.UserId == DemoUsers.Explorer).CanEditOrDelete.Should().BeTrue();
        blog.Comments.Single(comment => comment.UserId == DemoUsers.SecondExplorer).CanEditOrDelete.Should().BeFalse();
    }

    [Fact]
    public async Task Archived_blog_is_shown_with_its_comments()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var blog = await client.GetFromJsonAsync<BlogDetailDto>(
            $"/api/social/blogs/{BlogSeed.CommentedArchivedFestival.Id}", JsonOptions);

        blog!.Id.Should().Be(BlogSeed.CommentedArchivedFestival.Id);
        blog.Status.Should().Be(BlogStatus.Archived);
        blog.Comments.Should().ContainSingle(comment => comment.UserId == WellKnownUsers.Administrator);
    }

    [Fact]
    public async Task Listed_blogs_are_shown_with_their_score_and_a_blog_without_votes_scores_zero()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blogs = await client.GetFromJsonAsync<PageResult<BlogDto>>("/api/social/blogs/published", JsonOptions);

        blogs!.Items.Should().OnlyContain(blog => blog.Score == ScoreOf(BlogSeed.All.Single(seed => seed.Id == blog.Id)));
        blogs.Items.Should().ContainSingle(blog => blog.Id == BlogSeed.VotedLakeShore.Id)
            .Which.Score.Should().Be(ScoreOf(BlogSeed.VotedLakeShore));
        blogs.Items.Should().ContainSingle(blog => blog.Id == BlogSeed.PublishedRiverbank.Id)
            .Which.Score.Should().Be(0);
    }

    [Fact]
    public async Task Blog_page_shows_the_vote_of_the_user_who_opens_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var blog = await client.GetFromJsonAsync<BlogDetailDto>(
            $"/api/social/blogs/{BlogSeed.VotedLakeShore.Id}", JsonOptions);

        blog!.MyVote.Should().Be(BlogSeed.VotedLakeShore.Votes
            .Single(vote => vote.UserId == WellKnownUsers.Administrator).Type);
        blog.Score.Should().Be(ScoreOf(BlogSeed.VotedLakeShore));
    }

    [Fact]
    public async Task Draft_blog_cannot_be_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/blogs/{BlogSeed.FortressImpressions.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Unknown_blog_cannot_be_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/blogs/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Signed_in_user_gets_an_image_of_a_published_blog()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(
            $"/api/social/blogs/{BlogSeed.PublishedRiverbank.Id}/images/{ImageSeed.RiverbankPhotoOnPublishedBlog.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(SocialApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task Signed_in_user_gets_an_image_of_an_archived_blog()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(
            $"/api/social/blogs/{BlogSeed.CommentedArchivedFestival.Id}/images/{ImageSeed.FestivalPhotoOnArchivedBlog.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(SocialApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task Image_that_does_not_belong_to_the_published_blog_cannot_be_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(
            $"/api/social/blogs/{BlogSeed.PublishedRiverbank.Id}/images/{ImageSeed.OldFortressPhotoOnDraft.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Image_of_a_draft_blog_cannot_be_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(
            $"/api/social/blogs/{BlogSeed.FortressImpressions.Id}/images/{ImageSeed.OldFortressPhotoOnDraft.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static int ScoreOf(Blog blog) =>
        blog.Votes.Count(vote => vote.Type == VoteType.Upvote) - blog.Votes.Count(vote => vote.Type == VoteType.Downvote);
}
