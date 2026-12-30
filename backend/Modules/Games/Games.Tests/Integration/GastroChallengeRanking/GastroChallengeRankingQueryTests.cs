using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeRanking;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeRanking;

public sealed class GastroChallengeRankingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/gastro-challenges";

    public GastroChallengeRankingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData("administrator")]
    [InlineData("explorer")]
    [InlineData("venue")]
    public async Task Every_role_sees_the_final_ranking_from_the_comparisons_of_all_explorers(string role)
    {
        var skadarska = await GetVenueAsync(DemoVenueOwners.SkadarskaKuca);
        var konak = await GetVenueAsync(DemoVenueOwners.KonakSirmijum);
        var kafeterija = await GetVenueAsync(DemoVenueOwners.KafeterijaGradskiTrg);
        var challenge = ReseedWithEndedChallenge(skadarska, konak, kafeterija);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var ranking = await client.GetFromJsonAsync<GastroChallengeRankingDto>(
            $"{Url}/{challenge.Id}/ranking", JsonOptions);

        ranking!.Name.Should().Be(challenge.Name);
        ranking.Dish.Should().Be(challenge.Dish);
        ranking.City.Should().Be(challenge.City);
        ranking.EndsAt.Should().BeCloseTo(challenge.Period.EndsAt, TimeSpan.FromTicks(10));
        ranking.IsOngoing.Should().BeFalse();
        ranking.MinExplorers.Should().Be(5);
        ranking.NoWinnerReason.Should().BeNull();
        ranking.Entries.Should().Equal(
            new RankedEntryDto(
                challenge.Entries[0].Id, "Teleća čorba", ImageSeed.SkadarskaKucaDishPhoto.Id, skadarska.Name,
                Place: 1, WinPercentage: 100.0 * 4 / 6, Wins: 4, Losses: 2, ExplorerCount: 5, IsWinner: true),
            new RankedEntryDto(
                challenge.Entries[1].Id, "Riblja čorba", ImageSeed.KonakSirmijumDishPhoto.Id, konak.Name,
                Place: 2, WinPercentage: 20, Wins: 1, Losses: 4, ExplorerCount: 5, IsWinner: false),
            new RankedEntryDto(
                challenge.Entries[2].Id, "Paradajz čorba", ImageSeed.KafeterijaDishPhoto.Id, kafeterija.Name,
                Place: 3, WinPercentage: 100, Wins: 1, Losses: 0, ExplorerCount: 1, IsWinner: false));
    }

    [Fact]
    public async Task Duels_of_an_entry_come_with_the_names_of_its_opponents()
    {
        var skadarska = await GetVenueAsync(DemoVenueOwners.SkadarskaKuca);
        var konak = await GetVenueAsync(DemoVenueOwners.KonakSirmijum);
        var kafeterija = await GetVenueAsync(DemoVenueOwners.KafeterijaGradskiTrg);
        var challenge = ReseedWithEndedChallenge(skadarska, konak, kafeterija);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var duels = await client.GetFromJsonAsync<List<DuelDto>>(
            $"{Url}/{challenge.Id}/entries/{challenge.Entries[0].Id}/duels", JsonOptions);

        duels.Should().BeEquivalentTo(
        [
            new DuelDto(challenge.Entries[1].Id, konak.Name, Wins: 4, Losses: 1),
            new DuelDto(challenge.Entries[2].Id, kafeterija.Name, Wins: 0, Losses: 1)
        ]);
    }

    [Fact]
    public async Task Entry_of_another_challenge_has_no_duels_in_this_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var entryOfAnotherChallenge = GastroChallengeSeed.OngoingWithTastings.Entries[0];

        var response = await client.GetAsync(
            $"{Url}/{GastroChallengeSeed.EndedWithTastings.Id}/entries/{entryOfAnotherChallenge.Id}/duels");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<VenueInfoDto> GetVenueAsync(Guid ownerId)
    {
        using var scope = Factory.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<IHospitalityApi>().GetVenueByOwnerAsync(ownerId))!;
    }

    // Hospitality chooses the IDs of the demo venues, so this challenge cannot be a fixed seed. Five
    // explorers compare the first two dishes: four choose the first one and the fifth the second one.
    // The fifth explorer then chooses the third dish over the first one.
    private GastroChallenge ReseedWithEndedChallenge(VenueInfoDto first, VenueInfoDto second, VenueInfoDto third)
    {
        var startsAt = DateTime.UtcNow.AddDays(-3);
        var center = new Location(44.8176, 20.4645);
        var challenge = new GastroChallenge("Najbolja čorba", "Čorba", "Beograd",
            new ChallengeArea(center, 1000), new ChallengePeriod(startsAt, startsAt.AddDays(2)));
        challenge.Enter(DemoVenueOwners.SkadarskaKuca, first.Id, center,
            new DishOffer("Teleća čorba", "Sa domaćim hlebom", 410), ImageSeed.SkadarskaKucaDishPhoto.Id, startsAt);
        challenge.Enter(DemoVenueOwners.KonakSirmijum, second.Id, center,
            new DishOffer("Riblja čorba", "Od rečne ribe", 450), ImageSeed.KonakSirmijumDishPhoto.Id, startsAt);
        challenge.Enter(DemoVenueOwners.KafeterijaGradskiTrg, third.Id, center,
            new DishOffer("Paradajz čorba", "Sa bosiljkom", 300), ImageSeed.KafeterijaDishPhoto.Id, startsAt);

        var firstDish = challenge.Entries[0].Id;
        var secondDish = challenge.Entries[1].Id;
        var thirdDish = challenge.Entries[2].Id;
        var lastLog = LogWithChoice(challenge, secondDish);
        lastLog.RecordTasting(thirdDish, new Dictionary<Guid, int> { [secondDish] = 1 }, startsAt.AddHours(3));
        lastLog.ChooseBetterDish(thirdDish, startsAt.AddHours(3));

        Factory.Reseed<GamesDbContext>(
        [
            .. GamesSeed.All,
            challenge,
            LogWithChoice(challenge, firstDish),
            LogWithChoice(challenge, firstDish),
            LogWithChoice(challenge, firstDish),
            LogWithChoice(challenge, firstDish),
            lastLog
        ]);
        return challenge;
    }

    private static TastingLog LogWithChoice(GastroChallenge challenge, Guid betterDish)
    {
        var startsAt = challenge.Period.StartsAt;
        var log = new TastingLog(challenge.Id, Guid.NewGuid());
        log.RecordTasting(challenge.Entries[0].Id, new Dictionary<Guid, int>(), startsAt.AddHours(1));
        log.RecordTasting(challenge.Entries[1].Id, new Dictionary<Guid, int>(), startsAt.AddHours(2));
        log.ChooseBetterDish(betterDish, startsAt.AddHours(2));
        return log;
    }
}
