using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeEntries;
using Games.Domain.GastroChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeEntries;

public sealed class GastroChallengeEntriesCommandTests : BaseIntegrationTest
{
    private static readonly SaveEntryDto Request = new(
        "Ćevapi u kajmaku", "Deset komada u lepinji", 690.50m, ImageSeed.SkadarskaKucaDishPhoto.Id);

    public GastroChallengeEntriesCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venue_owner_enters_a_challenge_and_the_entry_is_saved_with_the_whole_dish()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.SkadarskaKuca, "venue");
        using var scope = Factory.Services.CreateScope();
        var venue = await scope.ServiceProvider.GetRequiredService<IHospitalityApi>()
            .GetVenueByOwnerAsync(DemoVenueOwners.SkadarskaKuca);

        var response = await client.PostAsJsonAsync(EntriesUrl(GastroChallengeSeed.OngoingEndingFirst), Request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var entry = StoredEntries(GastroChallengeSeed.OngoingEndingFirst).Should().ContainSingle().Subject;
        entry.OwnerId.Should().Be(DemoVenueOwners.SkadarskaKuca);
        entry.VenueId.Should().Be(venue!.Id);
        entry.Dish.Should().Be(new DishOffer(Request.DishName, Request.Description, Request.Price));
        entry.ImageId.Should().Be(Request.ImageId);
    }

    [Fact]
    public async Task Venue_outside_the_area_is_not_entered()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.KonakSirmijum, "venue");
        var request = Request with { ImageId = ImageSeed.KonakSirmijumDishPhoto.Id };

        var response = await client.PostAsJsonAsync(EntriesUrl(GastroChallengeSeed.OngoingEndingFirst), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredEntries(GastroChallengeSeed.OngoingEndingFirst).Should().BeEmpty();
    }

    [Fact]
    public async Task Venue_owner_cannot_enter_with_a_photo_somebody_else_uploaded()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.SkadarskaKuca, "venue");
        var request = Request with { ImageId = ImageSeed.KonakSirmijumDishPhoto.Id };

        var response = await client.PostAsJsonAsync(EntriesUrl(GastroChallengeSeed.OngoingEndingFirst), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredEntries(GastroChallengeSeed.OngoingEndingFirst).Should().BeEmpty();
    }

    [Fact]
    public async Task Venue_owner_changes_the_dish_of_their_entry()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.KafeterijaGradskiTrg, "venue");
        var request = Request with { ImageId = ImageSeed.KafeterijaNewDishPhoto.Id };

        var response = await client.PutAsJsonAsync(MyEntryUrl(GastroChallengeSeed.OngoingWithEntry), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var entry = StoredEntries(GastroChallengeSeed.OngoingWithEntry).Should().ContainSingle().Subject;
        entry.Dish.Should().Be(new DishOffer(request.DishName, request.Description, request.Price));
        entry.ImageId.Should().Be(request.ImageId);
    }

    [Fact]
    public async Task Withdrawn_entry_is_removed_from_the_challenge()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.KafeterijaGradskiTrg, "venue");

        var response = await client.DeleteAsync(MyEntryUrl(GastroChallengeSeed.OngoingWithEntry));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        StoredEntries(GastroChallengeSeed.OngoingWithEntry).Should().BeEmpty();
    }

    [Fact]
    public async Task Entry_whose_dish_has_been_tasted_is_not_withdrawn()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.KafeterijaGradskiTrg, "venue");

        var response = await client.DeleteAsync(MyEntryUrl(GastroChallengeSeed.OngoingWithTastings));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredEntries(GastroChallengeSeed.OngoingWithTastings)
            .Should().Contain(entry => entry.OwnerId == DemoVenueOwners.KafeterijaGradskiTrg);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("explorer", HttpStatusCode.Forbidden)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_a_venue_owner_can_enter_a_challenge(string? role, HttpStatusCode expectedStatus)
    {
        var client = ClientFor(role);

        var response = await client.PostAsJsonAsync(EntriesUrl(GastroChallengeSeed.OngoingEndingFirst), Request);

        response.StatusCode.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("explorer", HttpStatusCode.Forbidden)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_a_venue_owner_can_change_an_entry(string? role, HttpStatusCode expectedStatus)
    {
        var client = ClientFor(role);

        var response = await client.PutAsJsonAsync(MyEntryUrl(GastroChallengeSeed.OngoingWithEntry), Request);

        response.StatusCode.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("explorer", HttpStatusCode.Forbidden)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_a_venue_owner_can_withdraw_an_entry(string? role, HttpStatusCode expectedStatus)
    {
        var client = ClientFor(role);

        var response = await client.DeleteAsync(MyEntryUrl(GastroChallengeSeed.OngoingWithEntry));

        response.StatusCode.Should().Be(expectedStatus);
    }

    private HttpClient ClientFor(string? role)
    {
        return role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Explorer, role);
    }

    private List<ChallengeEntry> StoredEntries(GastroChallenge challenge)
    {
        using var context = Factory.CreateContext<GamesDbContext>();
        return context.GastroChallenges.Single(stored => stored.Id == challenge.Id).Entries.ToList();
    }

    private static string EntriesUrl(GastroChallenge challenge) => $"/api/games/gastro-challenges/{challenge.Id}/entries";

    private static string MyEntryUrl(GastroChallenge challenge) => $"{EntriesUrl(challenge)}/mine";
}
