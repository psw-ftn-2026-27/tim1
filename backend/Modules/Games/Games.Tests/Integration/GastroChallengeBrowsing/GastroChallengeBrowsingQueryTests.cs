using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeBrowsing;
using Games.Application.LocationChallenges;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeBrowsing;

public sealed class GastroChallengeBrowsingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/gastro-challenges";

    public GastroChallengeBrowsingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData("administrator")]
    [InlineData("explorer")]
    [InlineData("venue")]
    public async Task Every_role_sees_only_the_ongoing_challenges_and_the_one_that_ends_first_on_top(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);
        var expected = GastroChallengeSeed.All
            .Where(challenge => challenge.IsOngoingAt(DateTime.UtcNow))
            .OrderBy(challenge => challenge.Period.EndsAt)
            .Select(challenge => new OngoingGastroChallengeDto(
                challenge.Id, challenge.Name, challenge.Dish, challenge.City, challenge.Period.EndsAt));

        var challenges = await client.GetFromJsonAsync<List<OngoingGastroChallengeDto>>(Url, JsonOptions);

        challenges.Should().BeEquivalentTo(expected, options => options
            .WithStrictOrdering()
            .Using<DateTime>(date => date.Subject.Should().BeCloseTo(date.Expectation, TimeSpan.FromTicks(10)))
            .WhenTypeIs<DateTime>());
    }

    [Fact]
    public async Task Ended_challenge_can_still_be_opened_and_is_marked_as_over()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = GastroChallengeSeed.Ended;

        var challenge = await client.GetFromJsonAsync<GastroChallengeDto>($"{Url}/{seeded.Id}", JsonOptions);

        challenge.Should().BeEquivalentTo(
            new GastroChallengeDto(
                seeded.Name,
                seeded.Dish,
                seeded.City,
                seeded.Period.StartsAt,
                seeded.Period.EndsAt,
                new LocationDto(seeded.Area.Center.Latitude, seeded.Area.Center.Longitude),
                seeded.Area.RadiusMeters,
                IsOngoing: false),
            options => options
                .Using<DateTime>(date => date.Subject.Should().BeCloseTo(date.Expectation, TimeSpan.FromTicks(10)))
                .WhenTypeIs<DateTime>());
    }

    [Fact]
    public async Task Challenge_that_does_not_exist_cannot_be_opened()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
