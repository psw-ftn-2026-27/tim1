using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingQueryTests : BaseIntegrationTest
{
    private const string ReviewsUrl = "/api/exploration/tour-reviews";

    public TourReviewingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_sees_their_own_review_of_a_tour()
    {
        var review = TourReviewSeed.SecondExplorersSoldTrailReview;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/mine/{review.TourId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TourReviewDto>(JsonOptions);
        body!.Id.Should().Be(review.Id);
        body.Rating.Should().Be(review.Rating);
        body.Comment.Should().Be(review.Comment);
        body.ImageIds.Should().Equal(review.ImageIds);
    }

    [Fact]
    public async Task Tourist_who_has_not_reviewed_a_tour_finds_no_review_of_theirs()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/mine/{TourSeed.PublishedIronGate.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tourist_sees_the_tour_with_its_average_rating_review_count_and_rating_counts()
    {
        var tour = TourSeed.PublishedSoldTrail;
        var reviews = TourReviewSeed.All.Where(review => review.TourId == tour.Id).ToList();
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/tours/{tour.Id}/overview");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TourReviewOverviewDto>(JsonOptions);
        body!.Tour.Id.Should().Be(tour.Id);
        body.Tour.Name.Should().Be(tour.Name);
        body.Rating.ReviewCount.Should().Be(reviews.Count);
        body.Rating.AverageRating.Should().Be(reviews.Average(review => review.Rating));
        body.Rating.RatingCounts.Should().Equal(
            Enumerable.Range(1, 5).Select(rating => reviews.Count(review => review.Rating == rating)));
    }

    [Fact]
    public async Task Tour_without_reviews_shows_no_average_rating()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/tours/{TourSeed.PublishedVineyards.Id}/overview");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TourReviewOverviewDto>(JsonOptions);
        body!.Rating.AverageRating.Should().BeNull();
        body.Rating.ReviewCount.Should().Be(0);
    }

    [Fact]
    public async Task Reviews_of_a_draft_tour_are_not_shown()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/tours/{TourSeed.DraftWithKeypoints.Id}/overview");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("HighestRating")]
    [InlineData("LowestRating")]
    [InlineData("Newest")]
    [InlineData("Oldest")]
    public async Task Tourist_sorts_the_reviews_of_a_tour(string sort)
    {
        var tourId = TourSeed.PublishedSoldTrail.Id;
        var reviews = TourReviewSeed.All.Where(review => review.TourId == tourId);
        var expected = sort switch
        {
            "HighestRating" => reviews.OrderByDescending(review => review.Rating),
            "LowestRating" => reviews.OrderBy(review => review.Rating),
            "Newest" => reviews.OrderByDescending(review => review.CreatedAt),
            _ => reviews.OrderBy(review => review.CreatedAt),
        };
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/tours/{tourId}?sort={sort}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PageResult<TourReviewListItemDto>>(JsonOptions);
        body!.Items.Select(review => review.Id).Should().Equal(expected.Select(review => review.Id));
    }

    [Fact]
    public async Task Reviews_of_a_tour_come_in_pages_with_the_total_count()
    {
        var tourId = TourSeed.PublishedSoldTrail.Id;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/tours/{tourId}?page=2&pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PageResult<TourReviewListItemDto>>(JsonOptions);
        body!.Items.Should().ContainSingle();
        body.TotalCount.Should().Be(TourReviewSeed.All.Count(review => review.TourId == tourId));
    }

    [Fact]
    public async Task Any_explorer_sees_an_image_of_a_review()
    {
        var review = TourReviewSeed.SecondExplorersSoldTrailReview;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/{review.Id}/images/{review.ImageIds[0]}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(ExplorationApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task Image_that_the_review_does_not_show_is_not_served_through_it()
    {
        var review = TourReviewSeed.SecondExplorersSoldTrailReview;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{ReviewsUrl}/{review.Id}/images/{ImageSeed.ExplorersUnattachedImage.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
