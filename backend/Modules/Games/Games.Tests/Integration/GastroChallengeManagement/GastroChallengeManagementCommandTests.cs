using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeManagement;
using Games.Application.LocationChallenges;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeManagement;

public sealed class GastroChallengeManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/gastro-challenges";

    private static readonly PublishGastroChallengeDto GoulashRequest = new(
        "Gulaš za zimske dane", "Gulaš", "Subotica", DateTime.UtcNow.AddDays(7), new LocationDto(46.1005, 19.6651), 2500);

    public GastroChallengeManagementCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_publishes_a_challenge_that_is_saved_with_all_its_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.GastroChallenges.Count();

        var response = await client.PostAsJsonAsync(Url, GoulashRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var publishedId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GastroChallenges.Count().Should().Be(challengeCountBefore + 1);
        var stored = assertContext.GastroChallenges.Single(challenge => challenge.Id == publishedId);
        stored.Name.Should().Be(GoulashRequest.Name);
        stored.Dish.Should().Be(GoulashRequest.Dish);
        stored.City.Should().Be(GoulashRequest.City);
        stored.Area.Should().Be(new ChallengeArea(new Location(46.1005, 19.6651), 2500));
        stored.Period.StartsAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.Period.EndsAt.Should().BeCloseTo(GoulashRequest.EndsAt, TimeSpan.FromTicks(10));
    }

    // A local time is sent with the offset of its time zone instead of Z.
    [Fact]
    public async Task Challenge_whose_end_is_sent_with_an_offset_ends_at_the_same_moment()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = GoulashRequest with { EndsAt = GoulashRequest.EndsAt.ToLocalTime() };

        var response = await client.PostAsJsonAsync(Url, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var publishedId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GastroChallenges.Single(challenge => challenge.Id == publishedId).Period.EndsAt
            .Should().BeCloseTo(GoulashRequest.EndsAt, TimeSpan.FromTicks(10));
    }

    [Fact]
    public async Task Challenge_shorter_than_24_hours_is_not_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.GastroChallenges.Count();

        var response = await client.PostAsJsonAsync(Url, GoulashRequest with { EndsAt = DateTime.UtcNow.AddHours(23) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GastroChallenges.Count().Should().Be(challengeCountBefore);
    }

    [Fact]
    public async Task Visitor_who_is_not_signed_in_cannot_publish_a_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, GoulashRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("venue")]
    public async Task Only_an_administrator_can_publish_a_challenge(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.PostAsJsonAsync(Url, GoulashRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
