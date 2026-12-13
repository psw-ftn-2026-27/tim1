using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Domain.Images;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingCommandTests : BaseIntegrationTest
{
    private const string ReviewsUrl = "/api/exploration/tour-reviews";

    // The explorer bought this tour and walked half of it.
    private static readonly Guid BoughtTourId = TourSeed.PublishedIronGate.Id;
    // The explorer walked all of this tour, but never bought it.
    private static readonly Guid NotBoughtTourId = TourSeed.PublishedLakeside.Id;
    private static readonly Guid SeededReviewId = TourReviewSeed.SecondExplorersSoldTrailReview.Id;

    public TourReviewingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_who_bought_and_walked_most_of_a_tour_reviews_it_with_an_image()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var imageId = ImageSeed.ExplorersUnattachedImage.Id;
        var request = new CreateTourReviewDto(BoughtTourId, 5, "Odlična tura.", [imageId]);

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var reviewId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourReviews.Single(review => review.Id == reviewId);
        stored.TouristId.Should().Be(WellKnownUsers.Explorer);
        stored.TourId.Should().Be(BoughtTourId);
        stored.Rating.Should().Be(5);
        stored.Comment.Should().Be("Odlična tura.");
        stored.ImageIds.Should().Equal(imageId);
        stored.CompletionPercentage.Should().Be(TourExecutionSeed.ExplorersHalfwayIronGate.CompletionPercentage);
        assertContext.Images.Single(image => image.Id == imageId).Status.Should().Be(ImageStatus.Attached);
    }

    [Fact]
    public async Task Review_of_a_tour_that_was_not_purchased_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourReviewDto(NotBoughtTourId, 4, "Odlična tura.", []);

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Should().NotContain(review => review.TourId == NotBoughtTourId);
    }

    [Fact]
    public async Task Review_with_an_image_that_does_not_exist_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourReviewDto(BoughtTourId, 5, "Odlična tura.", [Guid.NewGuid()]);

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Should().NotContain(review => review.TourId == BoughtTourId);
    }

    [Fact]
    public async Task Tourist_who_has_not_confirmed_their_email_cannot_review_a_tour()
    {
        var client = Factory.CreateClientWithUnconfirmedEmailFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourReviewDto(BoughtTourId, 4, "Odlična tura.", []);

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Should().NotContain(review => review.TourId == BoughtTourId);
    }

    [Fact]
    public async Task Administrator_cannot_review_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateTourReviewDto(BoughtTourId, 4, "Odlična tura.", []);

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_review_a_tour()
    {
        var client = Factory.CreateClient();
        var request = new CreateTourReviewDto(BoughtTourId, 4, "Odlična tura.", []);

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tourist_changes_their_review_and_swaps_its_image()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var newImageId = ImageSeed.SecondExplorersUnattachedImage.Id;
        var oldImageId = ImageSeed.SecondExplorersReviewPhoto.Id;
        var request = new UpdateTourReviewDto(2, "Ipak prosečna.", [newImageId]);

        var response = await client.PutAsJsonAsync($"{ReviewsUrl}/{SeededReviewId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourReviews.Single(review => review.Id == SeededReviewId);
        stored.Rating.Should().Be(2);
        stored.Comment.Should().Be("Ipak prosečna.");
        stored.ImageIds.Should().Equal(newImageId);
        stored.LastModifiedAt.Should().BeAfter(TourReviewSeed.SecondExplorersSoldTrailReview.LastModifiedAt);
        assertContext.Images.Single(image => image.Id == newImageId).Status.Should().Be(ImageStatus.Attached);
        assertContext.Images.Single(image => image.Id == oldImageId).Status.Should().Be(ImageStatus.Unattached);
    }

    [Fact]
    public async Task Tourist_cannot_change_someone_elses_review()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new UpdateTourReviewDto(1, "Tuđa recenzija.", []);

        var response = await client.PutAsJsonAsync($"{ReviewsUrl}/{SeededReviewId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Single(review => review.Id == SeededReviewId).Rating
            .Should().Be(TourReviewSeed.SecondExplorersSoldTrailReview.Rating);
    }

    [Fact]
    public async Task Review_change_with_an_invalid_rating_is_rejected_and_the_review_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var request = new UpdateTourReviewDto(6, "Previše zvezdica.", []);

        var response = await client.PutAsJsonAsync($"{ReviewsUrl}/{SeededReviewId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourReviews.Single(review => review.Id == SeededReviewId);
        stored.Rating.Should().Be(TourReviewSeed.SecondExplorersSoldTrailReview.Rating);
        stored.ImageIds.Should().Equal(TourReviewSeed.SecondExplorersSoldTrailReview.ImageIds);
    }

    [Fact]
    public async Task Tourist_who_has_not_confirmed_their_email_cannot_change_a_review()
    {
        var client = Factory.CreateClientWithUnconfirmedEmailFor(WellKnownUsers.SecondExplorer, "explorer");
        var request = new UpdateTourReviewDto(1, "Promenjeno.", []);

        var response = await client.PutAsJsonAsync($"{ReviewsUrl}/{SeededReviewId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Single(review => review.Id == SeededReviewId).Rating
            .Should().Be(TourReviewSeed.SecondExplorersSoldTrailReview.Rating);
    }
}
