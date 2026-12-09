using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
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

        var response = await client.GetAsync($"{ReviewsUrl}/mine/{TourSeed.PublishedSoldTrail.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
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
