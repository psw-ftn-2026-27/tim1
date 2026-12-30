using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeTasting;
using Games.Application.LocationChallenges;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeTasting;

public sealed class GastroChallengeTastingCommandTests : BaseIntegrationTest
{
    private static readonly Dictionary<Guid, int> NoComparisons = [];
    private static readonly DishOffer Dish = new("Ćevapi", "Deset komada u lepinji", 690);

    public GastroChallengeTastingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task First_tasting_is_saved_and_leads_to_no_comparison()
    {
        var venue = await GetVenueAsync();
        var challenge = ChallengeWithEntryOf(venue);
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(TastingsUrl(challenge), TastingAt(venue, challenge.Entries[0]));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var log = StoredLog(challenge, WellKnownUsers.Explorer)!;
        var tasting = log.Tastings.Should().ContainSingle().Subject;
        tasting.EntryId.Should().Be(challenge.Entries[0].Id);
        tasting.TastedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        log.Comparisons.Should().BeEmpty();
    }

    [Fact]
    public async Task Second_tasting_is_saved_with_a_comparison_that_waits_for_a_choice()
    {
        var venue = await GetVenueAsync();
        var challenge = ChallengeWithEntryOf(venue);
        EnterInventedVenue(challenge);
        var earlierLog = new TastingLog(challenge.Id, WellKnownUsers.Explorer);
        earlierLog.RecordTasting(challenge.Entries[1].Id, NoComparisons, DateTime.UtcNow.AddHours(-1));
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge, earlierLog]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(TastingsUrl(challenge), TastingAt(venue, challenge.Entries[0]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var comparisonId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        var log = StoredLog(challenge, WellKnownUsers.Explorer)!;
        log.Tastings.Select(tasting => tasting.EntryId)
            .Should().BeEquivalentTo([challenge.Entries[0].Id, challenge.Entries[1].Id]);
        var comparison = log.Comparisons.Should().ContainSingle().Subject;
        comparison.Id.Should().Be(comparisonId);
        comparison.IsFinished.Should().BeFalse();
        ComparedEntries(comparison).Should().BeEquivalentTo([challenge.Entries[0].Id, challenge.Entries[1].Id]);
    }

    [Fact]
    public async Task Tasting_too_far_from_the_venue_is_not_saved()
    {
        var venue = await GetVenueAsync();
        var challenge = ChallengeWithEntryOf(venue);
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new RecordTastingDto(
            challenge.Entries[0].Id, new LocationDto(venue.Latitude + 0.01, venue.Longitude));

        var response = await client.PostAsJsonAsync(TastingsUrl(challenge), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredLog(challenge, WellKnownUsers.Explorer).Should().BeNull();
    }

    // The explorer tasted entry 1 before entry 2 and compared them. Another explorer's finished
    // comparison of entries 1 and 3 gives entry 1 two comparisons and entry 2 only one. The unfinished
    // comparison of entries 2 and 3 would make them equal, and then entry 1 would be the opponent.
    [Fact]
    public async Task Opponent_is_chosen_by_the_finished_comparisons_of_all_explorers()
    {
        var venue = await GetVenueAsync();
        var challenge = ChallengeWithEntryOf(venue);
        EnterInventedVenue(challenge);
        EnterInventedVenue(challenge);
        EnterInventedVenue(challenge);
        var entries = challenge.Entries;
        var now = DateTime.UtcNow;
        var ownLog = new TastingLog(challenge.Id, WellKnownUsers.Explorer);
        ownLog.RecordTasting(entries[1].Id, NoComparisons, now.AddHours(-3));
        ownLog.RecordTasting(entries[2].Id, NoComparisons, now.AddHours(-2));
        ownLog.ChooseBetterDish(entries[1].Id, now.AddHours(-2));
        var finishedLog = new TastingLog(challenge.Id, WellKnownUsers.SecondExplorer);
        finishedLog.RecordTasting(entries[1].Id, NoComparisons, now.AddHours(-3));
        finishedLog.RecordTasting(entries[3].Id, NoComparisons, now.AddHours(-2));
        finishedLog.ChooseBetterDish(entries[3].Id, now.AddHours(-2));
        var unfinishedLog = new TastingLog(challenge.Id, Guid.NewGuid());
        unfinishedLog.RecordTasting(entries[2].Id, NoComparisons, now.AddHours(-3));
        unfinishedLog.RecordTasting(entries[3].Id, NoComparisons, now.AddHours(-2));
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge, ownLog, finishedLog, unfinishedLog]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(TastingsUrl(challenge), TastingAt(venue, entries[0]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var comparison = StoredLog(challenge, WellKnownUsers.Explorer)!.PendingComparison!;
        ComparedEntries(comparison).Should().BeEquivalentTo([entries[2].Id, entries[0].Id]);
    }

    [Fact]
    public async Task Chosen_dish_is_saved_with_the_time_of_the_choice()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenge = GastroChallengeSeed.OngoingWithTastings;
        var request = new ChooseBetterDishDto(challenge.Entries[1].Id);

        var response = await client.PostAsJsonAsync(ChoiceUrl(challenge), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var comparison = StoredLog(challenge, WellKnownUsers.Explorer)!.Comparisons.Should().ContainSingle().Subject;
        comparison.WinnerEntryId.Should().Be(request.EntryId);
        comparison.ChosenAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Better_dish_cannot_be_chosen_after_the_challenge_has_ended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenge = GastroChallengeSeed.EndedWithTastings;
        var request = new ChooseBetterDishDto(challenge.Entries[1].Id);

        var response = await client.PostAsJsonAsync(ChoiceUrl(challenge), request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredLog(challenge, WellKnownUsers.Explorer)!.Comparisons.Single().IsFinished.Should().BeFalse();
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("venue", HttpStatusCode.Forbidden)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_record_a_tasting(string? role, HttpStatusCode expectedStatus)
    {
        var client = ClientFor(role);
        var challenge = GastroChallengeSeed.OngoingWithEntry;
        var request = new RecordTastingDto(challenge.Entries[0].Id, new LocationDto(45.0081, 19.8222));

        var response = await client.PostAsJsonAsync(TastingsUrl(challenge), request);

        response.StatusCode.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("venue", HttpStatusCode.Forbidden)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_choose_the_better_dish(string? role, HttpStatusCode expectedStatus)
    {
        var client = ClientFor(role);
        var challenge = GastroChallengeSeed.OngoingWithTastings;
        var request = new ChooseBetterDishDto(challenge.Entries[1].Id);

        var response = await client.PostAsJsonAsync(ChoiceUrl(challenge), request);

        response.StatusCode.Should().Be(expectedStatus);
    }

    private HttpClient ClientFor(string? role)
    {
        return role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Explorer, role);
    }

    // Hospitality chooses the ID of a demo venue, so a challenge with its entry cannot be a fixed seed.
    private async Task<VenueInfoDto> GetVenueAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var venue = await scope.ServiceProvider.GetRequiredService<IHospitalityApi>()
            .GetVenueByOwnerAsync(DemoVenueOwners.SkadarskaKuca);
        return venue!;
    }

    private static GastroChallenge ChallengeWithEntryOf(VenueInfoDto venue)
    {
        var location = new Location(venue.Latitude, venue.Longitude);
        var challenge = new GastroChallenge("Skadarlijski ručak", "Ćevapi", "Beograd",
            new ChallengeArea(location, 1000),
            new ChallengePeriod(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1)));
        challenge.Enter(DemoVenueOwners.SkadarskaKuca, venue.Id, location, Dish,
            ImageSeed.SkadarskaKucaDishPhoto.Id, DateTime.UtcNow);
        return challenge;
    }

    private static void EnterInventedVenue(GastroChallenge challenge)
    {
        challenge.Enter(Guid.NewGuid(), Guid.NewGuid(), challenge.Area.Center, Dish,
            ImageSeed.KafeterijaDishPhoto.Id, DateTime.UtcNow);
    }

    private static RecordTastingDto TastingAt(VenueInfoDto venue, ChallengeEntry entry)
    {
        return new RecordTastingDto(entry.Id, new LocationDto(venue.Latitude, venue.Longitude));
    }

    private TastingLog? StoredLog(GastroChallenge challenge, Guid explorerId)
    {
        using var context = Factory.CreateContext<GamesDbContext>();
        return context.TastingLogs.SingleOrDefault(log => log.ChallengeId == challenge.Id && log.ExplorerId == explorerId);
    }

    private static Guid[] ComparedEntries(Comparison comparison) => [comparison.FirstEntryId, comparison.SecondEntryId];

    private static string TastingsUrl(GastroChallenge challenge) => $"/api/games/gastro-challenges/{challenge.Id}/tastings";

    private static string ChoiceUrl(GastroChallenge challenge) =>
        $"/api/games/gastro-challenges/{challenge.Id}/comparisons/pending/choice";
}
