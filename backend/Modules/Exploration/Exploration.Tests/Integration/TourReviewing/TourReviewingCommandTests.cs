using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingCommandTests : BaseIntegrationTest
{
    private const string ReviewsUrl = "/api/exploration/tour-reviews";

    // The explorer has a seeded session of this tour, but no seeded purchase of it exists.
    private static readonly Guid WalkedTourId = TourSeed.PublishedIronGate.Id;

    public TourReviewingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Review_of_a_tour_that_was_not_purchased_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourReviewDto(WalkedTourId, 4, "Odlična tura.");

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Should().NotContain(review => review.TourId == WalkedTourId);
    }

    [Fact]
    public async Task Tourist_who_has_not_confirmed_their_email_cannot_review_a_tour()
    {
        var client = Factory.CreateClientWithUnconfirmedEmailFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateTourReviewDto(WalkedTourId, 4, "Odlična tura.");

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Should().NotContain(review => review.TourId == WalkedTourId);
    }

    [Fact]
    public async Task Administrator_cannot_review_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateTourReviewDto(WalkedTourId, 4, "Odlična tura.");

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_review_a_tour()
    {
        var client = Factory.CreateClient();
        var request = new CreateTourReviewDto(WalkedTourId, 4, "Odlična tura.");

        var response = await client.PostAsJsonAsync(ReviewsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
