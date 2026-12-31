using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeBrowsing;
using Games.Application.LocationChallenges;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;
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

    [Theory]
    [InlineData("administrator")]
    [InlineData("explorer")]
    [InlineData("venue")]
    public async Task Every_role_sees_only_the_ended_challenges_among_the_finished_and_the_one_that_ended_last_on_top(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);
        var expected = GastroChallengeSeed.All
            .Where(challenge => !challenge.IsOngoingAt(DateTime.UtcNow))
            .OrderByDescending(challenge => challenge.Period.EndsAt)
            .Select(challenge => new FinishedGastroChallengeDto(
                challenge.Id, challenge.Name, challenge.Dish, challenge.City, challenge.Period.EndsAt))
            .ToList();

        var finished = await client.GetFromJsonAsync<PageResult<FinishedGastroChallengeDto>>($"{Url}/finished", JsonOptions);

        finished!.TotalCount.Should().Be(expected.Count);
        finished.Items.Should().BeEquivalentTo(expected, options => options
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

    // Hospitality chooses the ID of a demo venue, so this entry cannot be a fixed seed.
    [Fact]
    public async Task Entered_venue_is_listed_with_its_dish_name_address_and_location()
    {
        using var scope = Factory.Services.CreateScope();
        var venue = (await scope.ServiceProvider.GetRequiredService<IHospitalityApi>()
            .GetVenueByOwnerAsync(DemoVenueOwners.SkadarskaKuca))!;
        var location = new Location(venue.Latitude, venue.Longitude);
        var challenge = new GastroChallenge("Skadarlijski ručak", "Teleća čorba", "Beograd",
            new ChallengeArea(location, 1000),
            new ChallengePeriod(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1)));
        challenge.Enter(DemoVenueOwners.SkadarskaKuca, venue.Id, location,
            new DishOffer("Teleća čorba", "Sa domaćim hlebom", 410.50m), ImageSeed.SkadarskaKucaDishPhoto.Id, DateTime.UtcNow);
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var entries = await client.GetFromJsonAsync<List<GastroChallengeEntryDto>>($"{Url}/{challenge.Id}/entries", JsonOptions);

        entries.Should().Equal(new GastroChallengeEntryDto(
            challenge.Entries.Single().Id, "Teleća čorba", "Sa domaćim hlebom", 410.50m, ImageSeed.SkadarskaKucaDishPhoto.Id,
            venue.Name, venue.Address, new LocationDto(venue.Latitude, venue.Longitude)));
    }

    [Fact]
    public async Task Photo_of_an_entered_dish_can_be_seen_through_its_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(
            $"{Url}/{GastroChallengeSeed.OngoingWithEntry.Id}/entries/images/{ImageSeed.KafeterijaDishPhoto.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsByteArrayAsync();
        content.Should().Equal(GamesApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task Photo_that_belongs_to_no_entry_cannot_be_seen_through_the_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(
            $"{Url}/{GastroChallengeSeed.OngoingWithEntry.Id}/entries/images/{ImageSeed.FortressGatePhoto.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
